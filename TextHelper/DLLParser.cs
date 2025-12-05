using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace TextHelper
{
    public class DLLParser
    {
        private Action<string> _logAction;

        public DLLParser(Action<string> logAction)
        {
            _logAction = logAction;
        }

        private void Log(string message)
        {
            _logAction?.Invoke(message);
        }

        public HashSet<string> GetAllNamespacesInAssembly(string assemblyPath)
        {
            var namespaces = new HashSet<string>();
            try
            {
                Assembly assembly = Assembly.LoadFrom(assemblyPath);

                Type[] types = assembly.GetTypes();
                foreach (Type type in types)
                {
                    if (!string.IsNullOrEmpty(type.Namespace))
                    {
                        if (namespaces.Contains(type.Namespace))
                        {
                            Log($"Found namespace: {type.Namespace}");
                        }
                        else
                        {
                            namespaces.Add(type.Namespace);
                        }
                    }
                }
            }
            catch (BadImageFormatException ex)
            {
                Log($"Error: The assembly at '{assemblyPath}' is not a valid .NET assembly. {ex.Message}");
            }
            catch (FileNotFoundException ex)
            {
                Log($"Error: The assembly file was not found at '{assemblyPath}'. {ex.Message}");
            }
            catch (Exception ex)
            {
                Log($"An unexpected error occurred: {ex.Message}");
            }

            return namespaces;
        }


        public List<ObjectModel> ParseDLL(string assemblyPath, string namespaceToGet)
        {
            var result = new List<ObjectModel>();
            try
            {
                Assembly assembly = Assembly.LoadFrom(assemblyPath);

                Type[] types = assembly.GetTypes();
                var filteredTypes = types.Where(t => t.Namespace == namespaceToGet);
                foreach (Type type in filteredTypes)
                {
                    if (!string.IsNullOrEmpty(type.Namespace))
                    {
                        var objectModel = new ObjectModel
                        {
                            Name = type.Name,
                            Namespace = type.Namespace,
                            Access = type.IsPublic ? "Public" : "Non-Public",
                            Definition = type.ToString(),
                            Description = type.GetCustomAttribute<DescriptionAttribute>()?.Description ?? string.Empty,
                            Properties = type.GetProperties().Select(p => new PropertyModel
                            {
                                Name = p.Name,
                                DataType = p.PropertyType.ToString(),
                                Access = p.GetMethod.IsPublic ? "Public" : "Non-Public",
                                IsPublic = p.GetMethod.IsPublic,
                                Definition = p.ToString(),
                                IsValueType = p.PropertyType.IsValueType,
                                Description = p.GetCustomAttribute<DescriptionAttribute>()?.Description ?? string.Empty
                            }).ToList()
                        };
                        result.Add(objectModel);
                    }
                }
            }
            catch (BadImageFormatException ex)
            {
                Log($"Error: The assembly at '{assemblyPath}' is not a valid .NET assembly. {ex.Message}");
            }
            catch (FileNotFoundException ex)
            {
                Log($"Error: The assembly file was not found at '{assemblyPath}'. {ex.Message}");
            }
            catch (Exception ex)
            {
                Log($"An unexpected error occurred: {ex.Message}");
            }
            return result;
        }

        private string TryToLower(string input, bool useToLower)
        {
            return useToLower ? input.ToLower() : input;
        }

        public string ToEntityMapClass(string assemblyPath, string namespaceToGet, string removeFromObjectname, bool useToLower)
        {
            var sb = new StringBuilder();
            var objects = ParseDLL(assemblyPath, namespaceToGet);
            foreach (var obj in objects)
            {
                sb.Append($"{{ \"{TryToLower(obj.Name.Replace(removeFromObjectname, ""), useToLower)}\", new HashSet<string> {{");
                int indexWithOutLast = obj.Properties.Count - 1;
                for (int i = 0; i < obj.Properties.Count; i++)
                {
                    PropertyModel prop = obj.Properties[i];
                    if ((prop.IsValueType || prop.DataType.Contains("string", StringComparison.InvariantCultureIgnoreCase)) && prop.IsPublic)
                        sb.Append($"\"{TryToLower(prop.Name, useToLower)}\"{(i == indexWithOutLast ? "" : ",")}");
                }
                sb.Append("}},");
                sb.AppendLine();
            }
            return sb.ToString();
        }
    }
}
