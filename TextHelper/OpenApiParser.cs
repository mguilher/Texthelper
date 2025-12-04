using Microsoft.OpenApi;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Security.Cryptography.Xml;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace TextHelper
{
    public class OpenApiParser : BaseParser
    {

        private Dictionary<string, string> dicParserClass = new Dictionary<string, string>();
        private Dictionary<string, string> dicParserPaths = new Dictionary<string, string>();
        private Dictionary<string, string> dicPathsNamespace = new Dictionary<string, string>();

        public OpenApiParser()
        {
            dicParserClass = new Dictionary<string, string>();
            dicParserPaths = new Dictionary<string, string>();
            dicPathsNamespace = new Dictionary<string, string>();
        }

        private string ChangeName(string name, bool toCamelCase)
        {
            if (string.IsNullOrEmpty(name)) return name;
            if (toCamelCase)
            {
                return ToCamel(name);
            }
            return ToPascal(name);
        }
        private string MapOpenApiTypeToCSharpType(string openApiType, string format)
        {
            if (string.IsNullOrEmpty(format))
            {
                return openApiType.ToLower() switch
                {
                    "string" => "string",
                    "integer" => "int",
                    "boolean" => "bool",
                    "number" => "double",
                    "array" => "List<object>",
                    "object" => "object",
                    _ => $"{openApiType}",
                };
            }

            if (openApiType.Contains(","))
            {
                var types = openApiType.Split(',').Select(t => t.Trim()).ToList();
                if (types.Contains("Null"))
                {
                    var nonNullType = types.FirstOrDefault(t => t != "Null");
                    if (nonNullType != null)
                    {
                        return MapOpenApiTypeToCSharpType(nonNullType, format) + "?";
                    }
                }
            }

            if (openApiType == "String" && format == "date-time")
            {
                return "DateTime";
            }

            if (openApiType == "Integer" && format == "int64")
            {
                return "long";
            }

            if (openApiType == "String" && format == "uuid")
            {
                return "Guid";
            }

            if (openApiType == "String" && format == "byte")
            {
                return "byte[]";
            }

            if (openApiType == "Integer" && format == "int32")
            {
                return "int";
            }

            if (openApiType == "Number" && format == "float")
            {
                return "float";
            }

            if (openApiType == "Number" && format == "double")
            {
                return "double";
            }

            return $"{openApiType}--{format}";
        }
        private string MakeInnerClass(string name, IOpenApiSchema component, bool toCamelCase)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"public class {ChangeName(name, toCamelCase)}");
            sb.AppendLine("{");
            foreach (var property in component.Properties)
            {

                if ((property.Value.Type == JsonSchemaType.Object) || (property.Value.Type == (JsonSchemaType.Null | JsonSchemaType.Object)))
                {
                    var refType = property.Value as OpenApiSchemaReference;
                    if (refType != null)
                    {
                        var refTypeName = refType.Reference.Id;
                        sb.AppendLine($"    public {ChangeName(refTypeName, toCamelCase)} {ChangeName(property.Key, toCamelCase)} {{ get; set; }}");
                        continue;
                    }
                }
                else if ((property.Value.Type == JsonSchemaType.Array) || (property.Value.Type == (JsonSchemaType.Null | JsonSchemaType.Array)))
                {
                    var refType = property.Value.Items as OpenApiSchemaReference;
                    if (refType != null)
                    {
                        var refTypeName = refType.Reference.Id;
                        sb.AppendLine($"    public List<{ChangeName(refTypeName, toCamelCase)}> {ChangeName(property.Key, toCamelCase)} {{ get; set; }}");
                        continue;
                    }
                }
                else
                {
                    sb.AppendLine($"    public {MapOpenApiTypeToCSharpType(property.Value.Type.Value.ToString(), property.Value.Format)} {ChangeName(property.Key, toCamelCase)} {{ get; set; }}");
                }
            }
            sb.AppendLine("}");

            return sb.ToString();
        }
        private void MakeClassFile(string name, IOpenApiSchema component, string objectNamespace, string outputDir, bool toCamelCase)
        {
            var pathObjectFile = System.IO.Path.Combine(outputDir, $"{ChangeName(name, toCamelCase)}.cs");
            using (var writer = new System.IO.StreamWriter(pathObjectFile, false, Encoding.UTF8))
            {

                writer.WriteLine("using System;");
                writer.WriteLine("using System.Collections.Generic;");
                writer.WriteLine();
                writer.WriteLine($"namespace {objectNamespace}");
                writer.WriteLine("{");
                writer.WriteLine($"// Auto-generated class for {ChangeName(name, toCamelCase)}");
                writer.WriteLine($"public class {ChangeName(name, toCamelCase)}");
                writer.WriteLine("{");
                foreach (var property in component.Properties)
                {

                    if ((property.Value.Type == JsonSchemaType.Object) || (property.Value.Type == (JsonSchemaType.Null | JsonSchemaType.Object)))
                    {
                        var refType = property.Value as OpenApiSchemaReference;
                        if (refType != null)
                        {
                            var refTypeName = refType.Reference.Id;
                            writer.WriteLine($"    public {ChangeName(refTypeName, toCamelCase)} {ChangeName(property.Key, toCamelCase)} {{ get; set; }}");
                            if (!dicParserClass.ContainsKey(refTypeName))
                            {
                                MakeClassFile(refTypeName, refType, objectNamespace, outputDir, toCamelCase);
                            }
                            continue;
                        }
                    }
                    else if ((property.Value.Type == JsonSchemaType.Array) || (property.Value.Type == (JsonSchemaType.Null | JsonSchemaType.Array)))
                    {
                        var refType = property.Value.Items as OpenApiSchemaReference;
                        if (refType != null)
                        {
                            var refTypeName = refType.Reference.Id;
                            writer.WriteLine($"    public List<{ChangeName(refTypeName, toCamelCase)}> {ChangeName(property.Key, toCamelCase)} {{ get; set; }}");
                            if (!dicParserClass.ContainsKey(refTypeName))
                            {
                                MakeClassFile(refTypeName, refType, objectNamespace, outputDir, toCamelCase);
                            }
                            continue;
                        }
                    }
                    else
                    {
                        writer.WriteLine($"    public {MapOpenApiTypeToCSharpType(property.Value.Type.Value.ToString(), property.Value.Format)} {ChangeName(property.Key, toCamelCase)} {{ get; set; }}");
                    }
                }
                writer.WriteLine("}");

                writer.WriteLine("}");
                writer.Flush();
                writer.Close();
            }
        }

        public void BindNamespaceToPath(IOpenApiSchema schema,string objectNamespace)
        {
            if (schema == null) return;

            foreach (var property in schema.Properties)
            {
                if ((property.Value.Type == JsonSchemaType.Object) || (property.Value.Type == (JsonSchemaType.Null | JsonSchemaType.Object)))
                {
                    var refType = property.Value as OpenApiSchemaReference;
                    if (refType != null)
                    {
                        var refTypeName = refType.Reference.Id;
                        if (!dicPathsNamespace.ContainsKey(refTypeName))
                        {
                            dicPathsNamespace.Add(refTypeName, $"{objectNamespace}.Requests");
                        }

                        BindNamespaceToPath(refType, objectNamespace);
                    }
                }
                else if ((property.Value.Type == JsonSchemaType.Array) || (property.Value.Type == (JsonSchemaType.Null | JsonSchemaType.Array)))
                {
                    var refType = property.Value.Items as OpenApiSchemaReference;
                    if (refType != null)
                    {
                        var refTypeName = refType.Reference.Id;
                        if (!dicPathsNamespace.ContainsKey(refTypeName))
                        {
                            dicPathsNamespace.Add(refTypeName, $"{objectNamespace}.Requests");
                        }

                        BindNamespaceToPath(refType.Items, objectNamespace);
                    }
                }
            }

            
        }

        private string PathMethod(string method, string actionName, string pathName, OpenApiOperation operation, bool hasToken, string objectNamespace, string outputDir, bool toCamelCase)
        {
            var sb = new StringBuilder();

            if (operation.Responses.ContainsKey("200") && operation.Responses["200"].Content != null)
            {
                var response = operation.Responses["200"];
                var refType = response.Content.ContainsKey("application/json")
                    ? response.Content["application/json"].Schema as OpenApiSchemaReference
                    : null;
                var parameters = new StringBuilder();
                var pathParameters = new StringBuilder();

                if (operation.Parameters != null)
                {
                    foreach (var param in operation.Parameters)
                    {
                        if (param.In == ParameterLocation.Path)
                        {
                            pathParameters.Append($"/{{{param.Name}}}");
                            parameters.Append($"{MapOpenApiTypeToCSharpType(param.Schema.Type.Value.ToString(), param.Schema.Format)} {ChangeName(param.Name, toCamelCase)}, ");
                        }
                        else if (param.In == ParameterLocation.Query)
                        {
                            parameters.Append($"{MapOpenApiTypeToCSharpType(param.Schema.Type.Value.ToString(), param.Schema.Format)} {ChangeName(param.Name, toCamelCase)}, ");
                        }
                    }
                }

                string requestBodyType = string.Empty;
                if (operation.RequestBody != null && operation.RequestBody.Content.ContainsKey("application/json"))
                {
                    requestBodyType = "object";
                    var requestBodySchema = operation.RequestBody.Content["application/json"].Schema as OpenApiSchemaReference;
                    if (requestBodySchema != null)
                    {
                        requestBodyType = $"{ChangeName(requestBodySchema.Reference.Id, toCamelCase)}";

                        if (dicPathsNamespace.ContainsKey(requestBodyType) == false)
                        {
                            dicPathsNamespace.Add(requestBodyType, $"{objectNamespace}.Requests");

                            var component = operation.RequestBody.Content["application/json"].Schema;
                            BindNamespaceToPath(component, objectNamespace);
                        }
                    }
                }
                else if (operation.RequestBody != null && operation.RequestBody.Content.ContainsKey("multipart/form-data"))
                {
                    requestBodyType = "object";
                    var requestBodySchema = operation.RequestBody.Content["multipart/form-data"].Schema as OpenApiSchemaReference;
                    if (requestBodySchema != null)
                    {
                        requestBodyType = $"{objectNamespace}.{ChangeName(requestBodySchema.Reference.Id, toCamelCase)}";
                    }
                }

                if (pathName.Contains("{"))
                {
                    sb.AppendLine($" [{method}(\"{pathName}\")]");
                }
                else
                {
                    sb.AppendLine($" [{method}(\"{pathName}{pathParameters}\")]");
                }

                string returnType = refType != null ? $"{ChangeName(refType.Reference.Id, toCamelCase)}" : "string";

                if(dicPathsNamespace.ContainsKey(returnType) == false)
                {
                    dicPathsNamespace.Add(returnType, $"{objectNamespace}.Responses");
                }

                sb.Append($"    Task<{returnType}> {ChangeName(actionName, toCamelCase)}Async (");
                if (hasToken)
                {
                    sb.Append("[Authorize(scheme: \"Bearer\")] string token, ");
                }
                sb.Append(parameters.ToString());
                if (!string.IsNullOrEmpty(requestBodyType))
                {
                    sb.Append($"[Body] {requestBodyType} body");
                }
                sb.AppendLine(");");
                sb.AppendLine();
            }
            else if (operation.Responses.ContainsKey("200"))
            {
                var parameters = new StringBuilder();
                var pathParameters = new StringBuilder();

                if (operation.Parameters != null)
                {
                    foreach (var param in operation.Parameters)
                    {
                        if (param.In == ParameterLocation.Path)
                        {
                            pathParameters.Append($"/{{{param.Name}}}");
                            parameters.Append($"{MapOpenApiTypeToCSharpType(param.Schema.Type.Value.ToString(), param.Schema.Format)} {ChangeName(param.Name, toCamelCase)}, ");
                        }
                    }
                }

                // Process request body
                string requestBodyType = string.Empty;

                if (operation.RequestBody != null && operation.RequestBody.Content.ContainsKey("application/json"))
                {
                    requestBodyType = "object";

                    var requestBodySchema = operation.RequestBody.Content["application/json"].Schema as OpenApiSchemaReference;
                    if (requestBodySchema != null)
                    {
                        requestBodyType = $"{ChangeName(requestBodySchema.Reference.Id, toCamelCase)}";

                        if (dicPathsNamespace.ContainsKey(requestBodyType) == false)
                        {
                            dicPathsNamespace.Add(requestBodyType, $"{objectNamespace}.Requests");
                        }
                    }
                }

                sb.AppendLine($" [{method}(\"{pathName}{pathParameters}\")]");
                sb.Append($"    Task<string> {ChangeName(actionName, toCamelCase)}Async (");
                if (hasToken)
                {
                    sb.Append("[Authorize(scheme: \"Bearer\")] string token, ");
                }
                sb.Append(parameters.ToString());
                if (!string.IsNullOrEmpty(requestBodyType)) 
                { 
                    sb.Append($"[Body] {requestBodyType} body");
                }
                sb.AppendLine(");");
                sb.AppendLine();
            }

            return sb.ToString();
        }
        private string ParsePathMethods(string pathName, IOpenApiPathItem value, bool hasToken, string objectNamespace, string outputDir, bool toCamelCase)
        {
            string actionName = pathName.Substring(pathName.LastIndexOf('/') + 1);

            if (pathName.Contains("{"))
            {
                try
                {
                    string[] tokens = pathName.Split('/', StringSplitOptions.RemoveEmptyEntries);
                    actionName = tokens.FirstOrDefault(t => t.Contains("{"));
                    int index = Array.IndexOf(tokens, actionName);
                    actionName = tokens[index - 1];
                }
                catch (Exception)
                {
                    actionName = pathName.Substring(0, pathName.LastIndexOf('/') + 1);
                }

            }

            if (value.Operations != null)
            {
                foreach (var operation in value.Operations)
                {
                    var method = operation.Key.ToString();
                    var operationId = operation.Value.OperationId;

                    return PathMethod(ChangeName(method, toCamelCase), actionName, pathName, operation.Value, hasToken, objectNamespace, outputDir, toCamelCase);
                    
                }
            }

            return string.Empty;
        }
        public string MakeClasses(string openApipath, string objectNamespace, string outputDir, bool toCamelCase)
        {
            var (openApiDocument, _) = OpenApiDocument.LoadAsync(openApipath).GetAwaiter().GetResult();

            bool hasToken = openApiDocument.Security.Any(s => s.Keys.Any(a => a.Reference.Id.Equals("Bearer")));

            foreach (var path in openApiDocument.Paths)
            {
                var pathName = path.Key;
                if (!dicParserPaths.ContainsKey(pathName))
                {
                    dicParserPaths.Add(pathName, ParsePathMethods(pathName, path.Value, hasToken, objectNamespace, outputDir, toCamelCase));
                }
            }

            foreach (var component in openApiDocument.Components.Schemas)
            {
                if (!dicParserClass.ContainsKey(component.Key))
                {
                    dicParserClass.Add(component.Key, outputDir);
                    string componentKey = ChangeName(component.Key, toCamelCase);
                    if (dicPathsNamespace.ContainsKey($"{componentKey}"))
                    {
                        string newDir = $"{outputDir}\\{dicPathsNamespace[componentKey]}";
                        if (!System.IO.Directory.Exists(newDir))
                        {
                            System.IO.Directory.CreateDirectory(newDir);
                        }
                        string newObjectNamespace = $"{dicPathsNamespace[componentKey]}";

                        MakeClassFile(component.Key, component.Value, newObjectNamespace, newDir, toCamelCase);
                    }
                    else
                    {
                        MakeClassFile(component.Key, component.Value, objectNamespace, outputDir, toCamelCase);
                    }
                        
                }
            }

            var pathObjectFile = System.IO.Path.Combine(outputDir, $"IApi.cs");
            using (var writer = new System.IO.StreamWriter(pathObjectFile, true, Encoding.UTF8))
            {
                writer.WriteLine("using System;");
                writer.WriteLine("using Refit; ");
                writer.WriteLine("using System.Threading.Tasks;");
                writer.WriteLine("using System.Collections.Generic;");
                writer.WriteLine("");
                writer.WriteLine("namespace " + objectNamespace);
                writer.WriteLine("{");
                writer.WriteLine("    public interface IApi");
                writer.WriteLine("    {");
                foreach (var pathMethod in dicParserPaths)
                {
                    writer.WriteLine(pathMethod.Value);
                    writer.Flush();
                }
                writer.WriteLine("    }");
                writer.WriteLine("}");
                writer.Close();
            }

            var sb = new StringBuilder();
            foreach (var classFile in dicParserClass)
            {
                sb.AppendLine($"Class {classFile.Key} generated at {classFile.Value}\\{ChangeName(classFile.Key, toCamelCase)}.cs");
            }
            return sb.ToString();
        }
        public void Parse(string openApipath, string objectNamespace, string outputDir, bool toCamelCase)
        {
            var (openApiDocument, _) = OpenApiDocument.LoadAsync(openApipath).GetAwaiter().GetResult();

            foreach (var component in openApiDocument.Components.Schemas)
            {
                var pathObjectFile = System.IO.Path.Combine(outputDir, $"{component.Key}.cs");
                using (var writer = new System.IO.StreamWriter(pathObjectFile, false, Encoding.UTF8))
                {
                    var dicInnerClass = new Dictionary<string, string>();

                    writer.WriteLine("using System;");
                    writer.WriteLine("using System.Collections.Generic;");
                    writer.WriteLine();
                    writer.WriteLine($"namespace {objectNamespace}");
                    writer.WriteLine("{");
                    writer.WriteLine($"// Auto-generated class for {ChangeName(component.Key, toCamelCase)}");
                    writer.WriteLine($"public class {ChangeName(component.Key, toCamelCase)}");
                    writer.WriteLine("{");
                    foreach (var property in component.Value.Properties)
                    {

                        if ((property.Value.Type == JsonSchemaType.Object) || (property.Value.Type == (JsonSchemaType.Null | JsonSchemaType.Object)))
                        {
                            var refType = property.Value as OpenApiSchemaReference;
                            if (refType != null)
                            {
                                var refTypeName = refType.Reference.Id;
                                writer.WriteLine($"    public {ChangeName(refTypeName, toCamelCase)} {ChangeName(property.Key, toCamelCase)} {{ get; set; }}");
                                if (!dicInnerClass.ContainsKey(refTypeName))
                                {
                                    dicInnerClass.Add(refTypeName, MakeInnerClass(refTypeName, refType, toCamelCase));
                                }
                                continue;
                            }
                        }
                        else if ((property.Value.Type == JsonSchemaType.Array) || (property.Value.Type == (JsonSchemaType.Null | JsonSchemaType.Array)))
                        {
                            var refType = property.Value.Items as OpenApiSchemaReference;
                            if (refType != null)
                            {
                                var refTypeName = refType.Reference.Id;
                                writer.WriteLine($"    public List<{ChangeName(refTypeName, toCamelCase)}> {ChangeName(property.Key, toCamelCase)} {{ get; set; }}");
                                if (!dicInnerClass.ContainsKey(refTypeName))
                                {
                                    dicInnerClass.Add(refTypeName, MakeInnerClass(refTypeName, refType, toCamelCase));
                                }
                                continue;
                            }
                        }
                        else
                        {
                            writer.WriteLine($"    public {MapOpenApiTypeToCSharpType(property.Value.Type.Value.ToString(), property.Value.Format)} {ChangeName(property.Key, toCamelCase)} {{ get; set; }}");
                        }
                    }
                    writer.WriteLine("}");

                    foreach (var innerClass in dicInnerClass)
                    {
                        writer.WriteLine();
                        writer.WriteLine($"// Auto-generated inner class for {ChangeName(innerClass.Key, toCamelCase)}");
                        writer.WriteLine(innerClass.Value);
                    }

                    writer.WriteLine("}");
                    writer.Flush();
                    writer.Close();
                }

            }
        }
    }
}
