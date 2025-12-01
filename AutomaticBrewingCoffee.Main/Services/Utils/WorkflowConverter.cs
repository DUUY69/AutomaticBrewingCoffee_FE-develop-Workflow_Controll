using System.Text.Json;
using AutomaticBrewingCoffee.Domain.Models;

namespace Services.Utils;

/// <summary>
/// Converter để chuyển đổi Workflow từ Database format sang Workflow_Controll format
/// </summary>
public static class WorkflowConverter
{
    /// <summary>
    /// Chuyển đổi Workflow từ Database sang JSON format của Workflow_Controll
    /// </summary>
    public static Dictionary<string, object> ConvertToWorkflowJson(Workflow workflow)
    {
        var steps = workflow.Steps?
            .OrderBy(s => s.Sequence)
            .Select(ConvertStep)
            .ToList() ?? new List<Dictionary<string, object>>();

        return new Dictionary<string, object>
        {
            ["id"] = workflow.WorkflowId,
            ["name"] = workflow.Name ?? workflow.WorkflowId,
            ["steps"] = steps
        };
    }

    /// <summary>
    /// Chuyển đổi Step từ Database sang format của Workflow_Controll
    /// </summary>
    private static Dictionary<string, object> ConvertStep(Step step)
    {
        // Parse RequestJson thành object, đảm bảo không có JsonElement
        Dictionary<string, object>? request = null;
        if (!string.IsNullOrWhiteSpace(step.RequestJson))
        {
            try
            {
                // Trim whitespace và kiểm tra lại
                var requestJsonTrimmed = step.RequestJson.Trim();
                if (!string.IsNullOrEmpty(requestJsonTrimmed))
                {
                    // Dùng JsonDocument để parse và convert đúng cách
                    using var doc = JsonDocument.Parse(requestJsonTrimmed);
                    request = ConvertJsonElementToDictionary(doc.RootElement);
                    
                    // Nếu request rỗng sau khi parse, có thể là JSON rỗng "{}"
                    if (request != null && request.Count == 0)
                    {
                        // Kiểm tra xem có phải là JSON rỗng không
                        if (requestJsonTrimmed.Trim() == "{}")
                        {
                            // Nếu là JSON rỗng, giữ nguyên để báo lỗi rõ ràng
                            request = new Dictionary<string, object>();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Nếu parse lỗi, tạo request rỗng
                // Có thể log exception ở đây nếu cần debug
                request = new Dictionary<string, object>();
            }
        }

        // Nếu request vẫn null (RequestJson null/empty), tạo request rỗng
        // Điều này có nghĩa là step không có request hợp lệ
        request ??= new Dictionary<string, object>();

        // Tạo step object
        var stepObj = new Dictionary<string, object>
        {
            ["id"] = step.StepCode ?? step.StepId,
            ["system"] = step.System.ToLower(),
            ["timeout"] = step.Timeout,
            ["request"] = request
        };

        return stepObj;
    }

    /// <summary>
    /// Convert JsonElement thành Dictionary/List/Object thực sự, không phải JsonElement
    /// </summary>
    private static object? ConvertJsonElementToValue(JsonElement element)
    {
        return element.ValueKind switch
        {
            JsonValueKind.Object => ConvertJsonElementToDictionary(element),
            JsonValueKind.Array => element.EnumerateArray().Select(ConvertJsonElementToValue).ToList(),
            JsonValueKind.String => element.GetString(),
            JsonValueKind.Number => element.TryGetInt64(out var intVal) ? intVal : element.GetDouble(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Null => null,
            _ => element.ToString()
        };
    }

    /// <summary>
    /// Convert JsonElement (object) thành Dictionary<string, object>
    /// </summary>
    private static Dictionary<string, object> ConvertJsonElementToDictionary(JsonElement element)
    {
        var dict = new Dictionary<string, object>();
        foreach (var prop in element.EnumerateObject())
        {
            dict[prop.Name] = ConvertJsonElementToValue(prop.Value) ?? (object)string.Empty;
        }
        return dict;
    }

    /// <summary>
    /// Serialize workflow thành JSON string
    /// </summary>
    public static string SerializeWorkflow(Workflow workflow)
    {
        var workflowJson = ConvertToWorkflowJson(workflow);
        return JsonSerializer.Serialize(workflowJson, new JsonSerializerOptions
        {
            WriteIndented = true, // Format đẹp để dễ đọc
            // Không dùng PropertyNamingPolicy vì Dictionary keys đã là lowercase đúng format
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        });
    }

    /// <summary>
    /// Generate tên file workflow từ Workflow entity
    /// </summary>
    public static string GenerateWorkflowName(Workflow workflow)
    {
        if (!string.IsNullOrEmpty(workflow.WorkflowName))
        {
            return workflow.WorkflowName;
        }

        // Generate từ Name
        if (!string.IsNullOrEmpty(workflow.Name))
        {
            var name = workflow.Name
                .ToLower()
                .Replace(" ", "_")
                .Replace("-", "_");
            
            // Loại bỏ ký tự đặc biệt
            name = System.Text.RegularExpressions.Regex.Replace(name, @"[^a-z0-9_]", "");
            
            return name;
        }

        // Fallback: dùng WorkflowId
        return workflow.WorkflowId.ToLower().Replace("-", "_");
    }
}

