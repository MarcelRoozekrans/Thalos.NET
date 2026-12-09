using YamlDotNet.Serialization;

namespace Thalos.Workflow.Yaml;

/// <summary>
/// The YamlDotNet static context that <see cref="ProcessLoader"/>'s typed pass deserializes through, so loading a process
/// needs no reflection and stays trim- and AOT-safe.
/// </summary>
[YamlStaticContext]
[YamlSerializable(typeof(ProcessLoader.ProcessDefinitionDto))]
[YamlSerializable(typeof(ProcessLoader.ProcessNodeDto))]
internal partial class ProcessYamlContext : StaticContext;
