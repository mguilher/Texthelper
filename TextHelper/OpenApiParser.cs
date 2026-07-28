using Microsoft.OpenApi;
using Microsoft.OpenApi.Reader;
using Microsoft.VisualBasic.Logging;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection.Metadata;
using System.Security.Cryptography.Xml;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace TextHelper
{
    public class OpenApiParser : BaseParser
    {

        private Action<string> _logAction;
        private Dictionary<string, string> dicParserClass = new Dictionary<string, string>();
        private Dictionary<string, string> dicParserPaths = new Dictionary<string, string>();
        private Dictionary<string, string> dicPathsNamespace = new Dictionary<string, string>();

        public OpenApiParser(Action<string> logAction)
        {
            dicParserClass = new Dictionary<string, string>();
            dicParserPaths = new Dictionary<string, string>();
            dicPathsNamespace = new Dictionary<string, string>();
            _logAction = logAction;
        }
        private void Log(string message)
        {
            _logAction?.Invoke(message);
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
                if (openApiType.Contains("Null,"))
                {
                    openApiType = openApiType.Replace("Null,", "").Trim();
                }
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
                List<string> types = openApiType.Split(',').Select(t => t.Trim()).ToList();
                if (types.Contains("Null", StringComparer.InvariantCultureIgnoreCase))
                {
                    var nonNullType = types.FirstOrDefault(t => t.ToLower() != "null");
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
                        string csharpType = "";
                        if (property.Value != null && property.Value.Type!=null && property.Value.Type.Value != null)
                        {
                            csharpType = MapOpenApiTypeToCSharpType(property.Value.Type.Value.ToString(), property.Value.Format);
                        }
                        else if(property.Value != null && property.Value.Type!=null)
                        {
                            csharpType = MapOpenApiTypeToCSharpType(property.Value.Type.ToString(), property.Value.Format);
                        }
                        writer.WriteLine($"    public {csharpType} {ChangeName(property.Key, toCamelCase)} {{ get; set; }}");
                    }
                }
                writer.WriteLine("}");

                writer.WriteLine("}");
                writer.Flush();
                writer.Close();
            }
        }

        private string TypeNoRef(string actionName, IOpenApiSchema schema, string objectNamespace, string outputDir, bool toCamelCase, string appendName)
        {
            if (schema != null)
            {
                string componentKey = $"{ChangeName(ToName(actionName), toCamelCase)}{appendName}";
                if (!dicParserClass.ContainsKey(componentKey) && schema.Properties != null && schema.Properties.Any())
                {
                    dicParserClass.Add(componentKey, outputDir);
                    if (dicPathsNamespace.ContainsKey($"{componentKey}"))
                    {
                        string newDir = $"{outputDir}\\{dicPathsNamespace[componentKey]}";
                        if (!System.IO.Directory.Exists(newDir))
                        {
                            System.IO.Directory.CreateDirectory(newDir);
                        }
                        string newObjectNamespace = $"{dicPathsNamespace[componentKey]}";

                        MakeClassFile(componentKey, schema, newObjectNamespace, newDir, toCamelCase);
                    }
                    else
                    {
                        MakeClassFile(componentKey, schema, objectNamespace, outputDir, toCamelCase);
                    }

                }
                else if (schema.Properties == null && schema.Properties.Any())
                {
                    dicParserClass.Add(componentKey, outputDir);
                    var pathObjectFile = System.IO.Path.Combine(outputDir, $"{ChangeName(componentKey, toCamelCase)}.cs");
                    System.IO.File.WriteAllText(pathObjectFile, $"namespace {objectNamespace} {{ public record {ChangeName(componentKey, toCamelCase)} {{ }} }}");
                }

                return componentKey;
            }

            return "string";
        }

        private void BindNamespaceToPath(IOpenApiSchema schema, string objectNamespace, string actionName)
        {
            if (schema == null) return;

            if(schema.Properties == null || !schema.Properties.Any()) return;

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

                        BindNamespaceToPath(refType, objectNamespace, actionName);
                    }
                    else if (property.Value != null)
                    {
                        var refTypeName = $"{ToName(actionName)}Request";
                        if (!dicPathsNamespace.ContainsKey(refTypeName))
                        {
                            dicPathsNamespace.Add(refTypeName, $"{objectNamespace}.Requests");
                        }

                        BindNamespaceToPath(property.Value, objectNamespace, actionName);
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

                        BindNamespaceToPath(refType.Items, objectNamespace, actionName);
                    }
                    else if (property.Value.Items != null)
                    {
                        var refTypeName = $"{ToName(actionName)}Request";
                        if (!dicPathsNamespace.ContainsKey(refTypeName))
                        {
                            dicPathsNamespace.Add(refTypeName, $"{objectNamespace}.Requests");
                        }

                        BindNamespaceToPath(property.Value.Items, objectNamespace, actionName);
                    }
                }
            }


        }
        private string PathMethod(string method, string actionName, string pathName, OpenApiOperation operation, bool hasToken, string objectNamespace, string outputDir, bool toCamelCase)
        {
            var responsesWithContent = operation.Responses.Count(r => operation.Responses[r.Key].Content != null);
            bool hasMultipleResponses = responsesWithContent > 1;

            if (operation.Responses.ContainsKey("200") && operation.Responses["200"].Content != null)
            {
                return PathMethodWithContent(method, actionName, pathName, operation, hasToken, objectNamespace, outputDir, toCamelCase, hasMultipleResponses);
            }
            else if (operation.Responses.ContainsKey("200"))
            {
                return PathMethodWithoutContent(method, actionName, pathName, operation, hasToken, objectNamespace, outputDir, toCamelCase, hasMultipleResponses);
            }

            return string.Empty;
        }
        private string PathMethodWithContent(string method, string actionName, string pathName, OpenApiOperation operation, bool hasToken, string objectNamespace, string outputDir, bool toCamelCase, bool useApiResponse)
        {
            var sb = new StringBuilder();
            var response = operation.Responses.ContainsKey("200") ? operation.Responses["200"] : operation.Responses.First(r => r.Key.StartsWith("2")).Value;
            var refType = response.Content.ContainsKey("application/json")
                ? response.Content["application/json"].Schema as OpenApiSchemaReference
                : null;

            string returnType = refType != null ? $"{ChangeName(refType.Reference.Id, toCamelCase)}" : "string";

            if (refType == null && response.Content["application/json"].Schema != null)
            {
                returnType = TypeNoRef(actionName, response.Content["application/json"].Schema, objectNamespace, outputDir, toCamelCase, "Response");
            }

            var (parameters, pathParameters, requestBodyType) = ExtractMethodParameters(operation, objectNamespace, toCamelCase, outputDir);

            if (dicPathsNamespace.ContainsKey(returnType) == false)
            {
                dicPathsNamespace.Add(returnType, $"{objectNamespace}.Responses");
            }

            AppendMethodSignature(sb, method, pathName, pathParameters.ToString(), actionName, returnType, hasToken, parameters.ToString(), requestBodyType, toCamelCase, useApiResponse);

            return sb.ToString();
        }
        private string PathMethodWithoutContent(string method, string actionName, string pathName, OpenApiOperation operation, bool hasToken, string objectNamespace, string outputDir, bool toCamelCase, bool useApiResponse)
        {
            var sb = new StringBuilder();

            var (parameters, pathParameters, requestBodyType) = ExtractMethodParameters(operation, objectNamespace, toCamelCase, outputDir);

            AppendMethodSignature(sb, method, pathName, pathParameters.ToString(), actionName, "string", hasToken, parameters.ToString(), requestBodyType, toCamelCase, useApiResponse);

            return sb.ToString();
        }

        private (StringBuilder parameters, StringBuilder pathParameters, string requestBodyType) ExtractMethodParameters(OpenApiOperation operation, string objectNamespace, bool toCamelCase, string outputDir)
        {
            var parameters = new StringBuilder();
            var pathParameters = new StringBuilder();

            if (operation.Parameters != null)
            {
                int paramIndex = 0;
                foreach (var param in operation.Parameters)
                {
                    if (param.In == ParameterLocation.Path)
                    {
                        pathParameters.Append($"/{{{param.Name}}}");
                        parameters.Append($"{MapOpenApiTypeToCSharpType(param.Schema.Type.Value.ToString(), param.Schema.Format)} {ChangeName(param.Name, toCamelCase)}{(paramIndex == operation.Parameters.Count - 1 ? "" : ", ")}");
                    }
                    else if (param.In == ParameterLocation.Query)
                    {
                        if (param.Schema.Type != null)
                        {
                            parameters.Append($"{MapOpenApiTypeToCSharpType(param.Schema.Type.Value.ToString(), param.Schema.Format)} {ChangeName(param.Name, toCamelCase)}{(paramIndex == operation.Parameters.Count - 1 ? "" : ", ")}");
                        }
                        else if (param.Schema.AnyOf != null && param.Schema.AnyOf.Count == 2)
                        {
                            var strType = param.Schema.AnyOf.FirstOrDefault(s => s.Type != JsonSchemaType.Null);
                            if (strType != null)
                            {
                                parameters.Append($"{MapOpenApiTypeToCSharpType(strType.Type.Value.ToString(), "")}? {ChangeName(param.Name, toCamelCase)}{(paramIndex == operation.Parameters.Count - 1 ? "" : ", ")}");
                            }
                        }
                    }
                    paramIndex++;
                }
            }

            string requestBodyType = string.Empty;
            bool isMultipart = false;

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
                        BindNamespaceToPath(component, objectNamespace, operation.OperationId);
                    }
                }

                var requestBodySchemaLocal = operation.RequestBody.Content["application/json"].Schema as OpenApiSchema;
                if (requestBodySchemaLocal != null)
                {
                    string actionName = $"{ChangeName(operation.OperationId, toCamelCase)}";
                    requestBodyType = TypeNoRef(actionName, requestBodySchemaLocal, objectNamespace, outputDir, toCamelCase, "Request");

                    if (dicPathsNamespace.ContainsKey(requestBodyType) == false)
                    {
                        dicPathsNamespace.Add(requestBodyType, $"{objectNamespace}.Requests");

                        BindNamespaceToPath(requestBodySchemaLocal, objectNamespace, operation.OperationId);
                    }
                }
            }
            else if (operation.RequestBody != null && operation.RequestBody.Content.ContainsKey("multipart/form-data"))
            {
                isMultipart = true;
                var requestBodySchema = operation.RequestBody.Content["multipart/form-data"].Schema;

                if (requestBodySchema != null && requestBodySchema.Properties != null)
                {
                    var multipartParams = new List<string>();

                    foreach (var property in requestBodySchema.Properties)
                    {
                        var propType = MapOpenApiTypeToCSharpType(property.Value.Type.Value.ToString(), property.Value.Format);
                        var propName = ChangeName(property.Key, toCamelCase);

                        if (property.Value.Format == "binary" || property.Value.Type == JsonSchemaType.String && property.Value.Format == "binary")
                        {
                            multipartParams.Add($"StreamPart {propName}");
                        }
                        else if (property.Value.Format == "byte" || propType == "byte[]")
                        {
                            multipartParams.Add($"ByteArrayPart {propName}");
                        }
                        else
                        {
                            multipartParams.Add($"[AliasAs(\"{property.Key}\")] {propType} {propName}");
                        }
                    }

                    requestBodyType = string.Join(", ", multipartParams);
                }
            }

            return (parameters, pathParameters, requestBodyType);
        }

        private void AppendMethodSignature(StringBuilder sb, string method, string pathName, string pathParameters, string actionName, string returnType, bool hasToken, string parametersStr, string requestBodyType, bool toCamelCase, bool useApiResponse = false)
        {
            bool isMultipart = requestBodyType.Contains("Part");

            if (isMultipart)
            {
                sb.AppendLine($" [Multipart]");
            }

            if (pathName.Contains("{"))
            {
                sb.AppendLine($" [{method}(\"{pathName}\")]");
            }
            else
            {
                sb.AppendLine($" [{method}(\"{pathName}{pathParameters}\")]");
            }

            // Usa ApiResponse<T> se necessário, caso contrário Task<T>
            string taskReturnType = useApiResponse ? $"IApiResponse<{returnType}>" : returnType;

            sb.Append($"    Task<{taskReturnType}> {ChangeName(actionName, toCamelCase)}Async (");
            if (hasToken)
            {
                sb.Append($"[Authorize(scheme: \"Bearer\")] string token{(string.IsNullOrWhiteSpace(parametersStr) && string.IsNullOrWhiteSpace(requestBodyType) ? "" : ",")} ");
            }
            sb.Append(parametersStr);
            if (!string.IsNullOrEmpty(requestBodyType))
            {
                if (isMultipart)
                {
                    sb.Append($"{(string.IsNullOrWhiteSpace(parametersStr) ? "" : ", ")}{requestBodyType}");
                }
                else
                {
                    sb.Append($"{(string.IsNullOrWhiteSpace(parametersStr) ? "" : ",")}[Body] {requestBodyType} body");
                }
            }
            sb.AppendLine(");");
            sb.AppendLine();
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

                    return PathMethod(ChangeName(method.ToLower(), toCamelCase), actionName, pathName, operation.Value, hasToken, objectNamespace, outputDir, toCamelCase);

                }
            }

            return string.Empty;
        }
        public string MakeClasses(string openApipath, string objectNamespace, string outputDir, bool toCamelCase)
        {
            ReadResult result = OpenApiDocument.LoadAsync(openApipath).GetAwaiter().GetResult();

            if (result == null)
            {
                return "Erro ao carregar o documento OpenAPI";
            }

            if (result.Diagnostic?.Errors.Count > 0)
            {
                var errors = string.Join(Environment.NewLine, result.Diagnostic.Errors.Select(e => e.Message));
                return $"Erros ao carregar o documento OpenAPI:{Environment.NewLine}{errors}";
            }

            var openApiDocument = result.Document;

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
                writer.WriteLine($"using {objectNamespace}.Requests;");
                writer.WriteLine($"using {objectNamespace}.Responses;");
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


        private JsonElement GetJsonProperty(JsonElement jsonElement, string propertyName)
        {
            if (jsonElement.TryGetProperty(propertyName, out JsonElement propertyValue))
            {
                return jsonElement;
            }
            else if (jsonElement.ValueKind == JsonValueKind.Object)
            {
                return GetJsonProperty(jsonElement.EnumerateObject().FirstOrDefault().Value, propertyName);
            }
            else if (jsonElement.ValueKind == JsonValueKind.Array)
            {
                return GetJsonProperty(jsonElement.EnumerateArray().FirstOrDefault(), propertyName);
            }

            return new JsonElement();
        }

        public string ExtractJson(string openApipath)
        {
            string jsonContent = System.IO.File.ReadAllText(openApipath);

            JsonDocument jsonDocument = JsonDocument.Parse(jsonContent);

            var openApiElement = GetJsonProperty(jsonDocument.RootElement, "openapi");

            string newFilePath = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(openApipath), "openapi_extracted.json");

            using (var writer = new System.IO.StreamWriter(newFilePath, true, Encoding.UTF8))
            {
                writer.WriteLine(openApiElement.GetRawText());
            }

            return newFilePath;
        }

    }
}
