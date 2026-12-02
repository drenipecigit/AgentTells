using System.Collections;
using AgentTells.Shop.Security;

namespace AgentTells.Tests;

// The lab holes may only be turned on from the command line. A forgotten environment variable
// must stop the app from starting. These tests pass their own list of variables:
// no test sets a real environment variable.
public class LabFlagSourceGuardTests
{
    private static Hashtable MakeVariables(string name, string value)
    {
        Hashtable variables = new Hashtable();
        variables["PATH"] = "C:\\Windows";
        variables[name] = value;
        return variables;
    }

    [Theory]
    [InlineData("Shop__EnableVulnerabilities")]
    [InlineData("Shop:EnableVulnerabilities")]
    [InlineData("ASPNETCORE_Shop__EnableVulnerabilities")]
    [InlineData("ASPNETCORE_Shop:EnableVulnerabilities")]
    [InlineData("DOTNET_Shop__EnableVulnerabilities")]
    [InlineData("DOTNET_Shop:EnableVulnerabilities")]
    public void Throws_WhenAnyVariableNameTurnsTheFlagOn(string name)
    {
        Hashtable variables = MakeVariables(name, "true");

        InvalidOperationException error =
            Assert.Throws<InvalidOperationException>(() => LabFlagSourceGuard.ThrowIfSetByEnvironment(variables));

        Assert.StartsWith("Refusing to start:", error.Message);
        Assert.Contains(name, error.Message);
        Assert.Contains("--Shop:EnableVulnerabilities=true", error.Message);
    }

    // The whole message, so whoever sees the refused start knows what to remove and what to do instead.
    [Fact]
    public void Message_SaysWhichVariableAndWhatToDoInstead()
    {
        Hashtable variables = MakeVariables("Shop__EnableVulnerabilities", "true");

        InvalidOperationException error =
            Assert.Throws<InvalidOperationException>(() => LabFlagSourceGuard.ThrowIfSetByEnvironment(variables));

        string expectedMessage =
            "Refusing to start: the lab holes are turned on by the environment variable Shop__EnableVulnerabilities. " +
            "Remove it, and turn the lab holes on only with the command line argument --Shop:EnableVulnerabilities=true.";
        Assert.Equal(expectedMessage, error.Message);
    }

    // Windows variable names are not case sensitive, and neither is ASP.NET Core configuration.
    [Theory]
    [InlineData("shop__enablevulnerabilities")]
    [InlineData("SHOP__ENABLEVULNERABILITIES")]
    [InlineData("aspnetcore_shop__enablevulnerabilities")]
    public void Throws_WhateverTheCaseOfTheName(string name)
    {
        Hashtable variables = MakeVariables(name, "true");

        Assert.Throws<InvalidOperationException>(() => LabFlagSourceGuard.ThrowIfSetByEnvironment(variables));
    }

    // The same values as LabSettings: "True" and " true " also mean ON.
    [Theory]
    [InlineData("True")]
    [InlineData("TRUE")]
    [InlineData(" true ")]
    public void Throws_ForEveryValueThatMeansOn(string value)
    {
        Hashtable variables = MakeVariables("Shop__EnableVulnerabilities", value);

        Assert.Throws<InvalidOperationException>(() => LabFlagSourceGuard.ThrowIfSetByEnvironment(variables));
    }

    // A value that LabSettings reads as OFF does not open the holes, so it does not stop the app.
    [Theory]
    [InlineData("false")]
    [InlineData("False")]
    [InlineData("")]
    [InlineData("yes")]
    [InlineData("1")]
    public void DoesNotThrow_WhenTheValueMeansOff(string value)
    {
        Hashtable variables = MakeVariables("Shop__EnableVulnerabilities", value);

        LabFlagSourceGuard.ThrowIfSetByEnvironment(variables);
    }

    [Fact]
    public void DoesNotThrow_WhenNoVariableIsSet()
    {
        Hashtable variables = new Hashtable();
        variables["PATH"] = "C:\\Windows";
        variables["ASPNETCORE_ENVIRONMENT"] = "Development";

        LabFlagSourceGuard.ThrowIfSetByEnvironment(variables);
    }

    // A similar name that ASP.NET Core does not read as the flag is not refused.
    [Fact]
    public void DoesNotThrow_ForAnotherVariableThatMentionsTheFlag()
    {
        Hashtable variables = MakeVariables("MY_Shop__EnableVulnerabilities", "true");

        LabFlagSourceGuard.ThrowIfSetByEnvironment(variables);
    }
}
