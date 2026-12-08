using Thalos.Workflow;

namespace Thalos.Tests.Workflow;

/// <summary>
/// YamlDotNet's static generator adds types to Thalos.NET.Workflow for <see cref="ProcessLoader"/>'s typed pass. None of
/// them is a supported API, so the assembly exports no type from the <c>Thalos.Workflow.Yaml</c> namespace.
/// </summary>
public sealed class ProcessYamlContextAccessibilityTests
{
    // Red: declare ProcessYamlContext `public partial`; it is then exported.
    // Red: pin Vecc.YamlDotNet.Analyzers.StaticGenerator to 18.1.0; an `internal` context then fails with CS0262, and
    // with a public context the generator also exports StaticTypeInspector.
    [Fact]
    public void The_workflow_assembly_exports_no_generated_yaml_type()
    {
        var exported = typeof(ProcessLoader).Assembly.GetExportedTypes()
            .Where(t => string.Equals(t.Namespace, "Thalos.Workflow.Yaml", StringComparison.Ordinal))
            .Select(t => t.FullName);

        exported.Should().BeEmpty();
    }

    // Guards the test above against passing because the generated types were renamed or moved: both still exist.
    // Red: remove [YamlStaticContext] from ProcessYamlContext; StaticTypeInspector is then not generated.
    [Theory]
    [InlineData("Thalos.Workflow.Yaml.ProcessYamlContext")]
    [InlineData("Thalos.Workflow.Yaml.StaticTypeInspector")]
    public void The_generated_yaml_type_exists_and_is_internal(string fullName)
    {
        var type = typeof(ProcessLoader).Assembly.GetType(fullName);

        type.Should().NotBeNull();
        type!.IsNotPublic.Should().BeTrue();
    }
}
