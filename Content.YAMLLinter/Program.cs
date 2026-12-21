using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Content.IntegrationTests;
using Content.IntegrationTests.Utility;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;
using Robust.Shared.Reflection;
using Robust.Shared.Serialization.Markdown.Validation;
using Robust.Shared.Timing;
using Robust.Shared.Utility;
using Robust.UnitTesting;
using Robust.UnitTesting.Pool;

namespace Content.YAMLLinter
{
    internal static class Program
    {
        private static readonly ExternalTestContext TestContext = new("YAML Linter", Console.Out); // Trauma - doesn't void output...

        // BW: the engine also skips abstract types and [Reflect(false)] when validating static fields
        private static readonly Type[] TestTypes = typeof(PoolManager).Assembly.GetTypes()
            .Where(type => !type.IsAbstract && type.GetCustomAttribute<ReflectAttribute>(false)?.Discoverable != false)
            .ToArray();

        private static async Task<int> Main(string[] _)
        {
            GameDataScrounger.NoScrounging = true; // Ugly hack for YAML Linter.
            PoolManager.StartupForTools(); // BW
            try
            {
                return await Lint();
            }
            finally
            {
                PoolManager.Shutdown();
            }
        }

        private static async Task<int> Lint() // BW
        {
            var stopwatch = new Stopwatch();
            stopwatch.Start();

            var (errors, fieldErrors) = await RunValidation();

            var count = errors.Values.Sum(nodes => nodes.Count) + fieldErrors.Count; // BW

            if (count == 0)
            {
                Console.WriteLine($"No errors found in {(int) stopwatch.Elapsed.TotalMilliseconds} ms.");
                return 0;
            }

            foreach (var (file, errorHashset) in errors)
            {
                foreach (var errorNode in errorHashset)
                {
                    // TODO YAML LINTER Fix inheritance
                    // If a parent/abstract prototype has na error, this will misreport the file name (but with the correct line/column).
                    Console.WriteLine($"::error in {file}({errorNode.Node.Start.Line},{errorNode.Node.Start.Column})  {errorNode.ErrorReason}");
                }
            }

            foreach (var error in fieldErrors)
            {
                Console.WriteLine(error);
            }

            Console.WriteLine($"{count} errors found in {(int) stopwatch.Elapsed.TotalMilliseconds} ms.");
            return -1;
        }

        // Trauma - removed ValidateClient/ValidateServer, named these tuple fields
        private static async Task<(Dictionary<string, HashSet<ErrorNode>> YamlErrors, List<string> FieldErrors)> ValidateInstance(
            RobustIntegrationTest.IntegrationInstance instance)
        {
            var protoMan = instance.ResolveDependency<IPrototypeManager>();
            Dictionary<string, HashSet<ErrorNode>> yamlErrors = default!;
            List<string> fieldErrors = default!;

            await instance.WaitPost(() =>
            {
                var engineErrors = protoMan.ValidateDirectory(new ResPath("/EnginePrototypes"), out var engPrototypes);
                yamlErrors = protoMan.ValidateDirectory(new ResPath("/Prototypes"), out var prototypes);

                // Merge engine & content prototypes
                foreach (var (kind, instances) in engPrototypes)
                {
                    if (prototypes.TryGetValue(kind, out var existing))
                        existing.UnionWith(instances);
                    else
                        prototypes[kind] = instances;
                }

                foreach (var (kind, set) in engineErrors)
                {
                    if (yamlErrors.TryGetValue(kind, out var existing))
                        existing.UnionWith(set);
                    else
                        yamlErrors[kind] = set;
                }

                fieldErrors = protoMan.ValidateStaticFields(prototypes);

                // BW: the integration tests aren't loaded here, so check the prototype IDs in them separately
                foreach (var type in TestTypes)
                {
                    fieldErrors.AddRange(protoMan.ValidateStaticFields(type, prototypes));
                }
            });

            return (yamlErrors, fieldErrors);
        }

        public static async Task<(Dictionary<string, HashSet<ErrorNode>> YamlErrors, List<string> FieldErrors)>
            RunValidation()
        {
            // BW start
            await using var pair = await PoolManager.GetServerClient(
                new PoolSettings { NoLoadTestPrototypes = true }, TestContext);

            var client = new ValidationTypes(pair.Client);
            var server = new ValidationTypes(pair.Server);
            var yamlErrors = new Dictionary<string, HashSet<ErrorNode>>();

            var serverTask = ValidateInstance(pair.Server);
            var clientTask = ValidateInstance(pair.Client);
            await Task.WhenAll(serverTask, clientTask);
            var serverErrors = await serverTask;
            var clientErrors = await clientTask;
            // BW end

            foreach (var (key, val) in serverErrors.YamlErrors)
            {
                // Include all server errors marked as always relevant
                var newErrors = val.Where(n => n.AlwaysRelevant).ToHashSet();

                // We include sometimes-relevant errors if they exist both for the client & server
                if (clientErrors.YamlErrors.TryGetValue(key, out var clientVal))
                    newErrors.UnionWith(val.Intersect(clientVal));

                // Include any errors that relate to server-only types
                foreach (var errorNode in val)
                {
                    if (errorNode is FieldNotFoundErrorNode fieldNotFoundNode && !client.Recognizes(fieldNotFoundNode.FieldType, server)) // BW
                    {
                        newErrors.Add(errorNode);
                    }
                }

                if (newErrors.Count != 0)
                    yamlErrors[key] = newErrors;
            }

            // Next add any always-relevant client errors.
            foreach (var (key, val) in clientErrors.YamlErrors)
            {
                var newErrors = val.Where(n => n.AlwaysRelevant).ToHashSet();

                // Include any errors that relate to client-only types
                foreach (var errorNode in val)
                {
                    if (errorNode is FieldNotFoundErrorNode fieldNotFoundNode
                        && !server.Recognizes(fieldNotFoundNode.FieldType, client)) // BW
                    {
                        newErrors.Add(errorNode);
                    }
                }

                if (newErrors.Count == 0)
                    continue;

                if (yamlErrors.TryGetValue(key, out var errors))
                    errors.UnionWith(newErrors);
                else
                    yamlErrors[key] = newErrors;
            }

            // Finally, combine the prototype ID field errors.
            var fieldErrors = serverErrors.FieldErrors
                .Concat(clientErrors.FieldErrors)
                .Distinct()
                .ToList();

            await pair.CleanReturnAsync();
            return (yamlErrors, fieldErrors);
        }

        private sealed class ValidationTypes(RobustIntegrationTest.IntegrationInstance instance) // BW
        {
            private readonly HashSet<Assembly> _assemblies = instance.ResolveDependency<IReflectionManager>().Assemblies.ToHashSet();
            private readonly IComponentFactory _components = instance.ResolveDependency<IComponentFactory>();

            public bool Recognizes(Type type, ValidationTypes source)
            {
                // The same component can be a different type on each side.
                if (source._components.TryGetRegistration(type, out var registration))
                    return _components.TryGetRegistration(registration.Name, out _);

                return _assemblies.Contains(type.Assembly);
            }
        }
    }
}
