using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using Dalamud.Plugin.Services;

namespace FfxivVfxDemo;

public static class SheetRowHelpers
{
    private static readonly string[] SheetNamespaces =
    {
        "Lumina.Excel.GeneratedSheets2",
        "Lumina.Excel.GeneratedSheets",
        "Lumina.Excel.Sheets"
    };

    private static readonly string[] SheetAssemblyNames =
    {
        "Lumina",
        "Lumina.Excel",
        "Lumina.Excel.GeneratedSheets",
        "Lumina.Excel.GeneratedSheets2"
    };

    private static readonly string[] NameCandidates =
    {
        "Name",
        "Singular",
        "Plural",
        "Key",
        "Text"
    };

    public static string GetDisplayName<T>(T row, string fallback)
    {
        return GetDisplayName((object)row!, fallback);
    }

    public static string GetDisplayName(object row, string fallback)
    {
        foreach (var name in NameCandidates)
        {
            var prop = row.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
            if (prop == null)
            {
                continue;
            }

            var value = prop.GetValue(row);
            var text = value?.ToString();
            if (!string.IsNullOrWhiteSpace(text))
            {
                return text;
            }
        }

        return fallback;
    }

    public static bool TryGetUInt16<T>(T row, out ushort value, params string[] names)
    {
        return TryGetUInt16((object)row!, out value, names);
    }

    public static bool TryGetUInt16(object row, out ushort value, params string[] names)
    {
        foreach (var name in names)
        {
            var prop = row.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
            if (prop == null)
            {
                continue;
            }

            var raw = prop.GetValue(row);
            if (raw == null)
            {
                continue;
            }

            if (TryConvertToUInt16(raw, out value))
            {
                return true;
            }
        }

        value = 0;
        return false;
    }

    public static bool TryGetRowId(object row, out uint value)
    {
        return TryGetUInt32(row, out value, "RowId", "RowID");
    }

    public static System.Collections.IEnumerable? GetSheet(IDataManager dataManager, string sheetName)
    {
        var sheetType = ResolveSheetType(sheetName);
        if (sheetType == null)
        {
            return null;
        }

        var method = GetExcelSheetMethod();
        if (method == null)
        {
            return null;
        }

        var generic = method.MakeGenericMethod(sheetType);
        var sheet = generic.Invoke(dataManager, null);
        return sheet as System.Collections.IEnumerable;
    }

    private static Type? ResolveSheetType(string sheetName)
    {
        var assemblies = GetLuminaAssemblies();
        foreach (var ns in SheetNamespaces)
        {
            var fullName = $"{ns}.{sheetName}";
            foreach (var assembly in assemblies)
            {
                Type? type = null;
                try
                {
                    type = assembly.GetType(fullName, false, false);
                }
                catch
                {
                    // Ignore broken types and continue searching.
                }

                if (type != null)
                {
                    return type;
                }
            }
        }

        var fallback = assemblies
            .SelectMany(assembly =>
            {
                try
                {
                    return assembly.GetTypes();
                }
                catch (ReflectionTypeLoadException ex)
                {
                    return ex.Types.Where(t => t != null)!;
                }
            })
            .Where(type => type != null
                && type.Namespace != null
                && type.Namespace.StartsWith("Lumina.Excel", StringComparison.OrdinalIgnoreCase)
                && string.Equals(type.Name, sheetName, StringComparison.OrdinalIgnoreCase))
            .Distinct()
            .ToList();

        return fallback.Count == 1 ? fallback[0] : null;
    }

    private static IEnumerable<Assembly> GetLuminaAssemblies()
    {
        var assemblies = AppDomain.CurrentDomain.GetAssemblies().ToList();
        var loadContext = AssemblyLoadContext.GetLoadContext(Assembly.GetExecutingAssembly());

        foreach (var name in SheetAssemblyNames)
        {
            try
            {
                var assembly = loadContext?.LoadFromAssemblyName(new AssemblyName(name)) ?? Assembly.Load(name);
                assemblies.Add(assembly);
            }
            catch
            {
                // Best-effort; some assemblies may not exist in this build.
            }
        }

        var dalamudDir = Path.GetDirectoryName(typeof(IDataManager).Assembly.Location);
        if (!string.IsNullOrWhiteSpace(dalamudDir))
        {
            TryLoadLuminaFromPath(assemblies, loadContext, Path.Combine(dalamudDir, "Lumina.dll"));
            TryLoadLuminaFromPath(assemblies, loadContext, Path.Combine(dalamudDir, "Lumina.Excel.dll"));
        }

        return assemblies
            .Where(assembly => assembly.GetName().Name?.StartsWith("Lumina", StringComparison.OrdinalIgnoreCase) == true)
            .Distinct();
    }

    private static void TryLoadLuminaFromPath(List<Assembly> assemblies, AssemblyLoadContext? loadContext, string path)
    {
        if (!File.Exists(path))
        {
            return;
        }

        try
        {
            var assembly = loadContext?.LoadFromAssemblyPath(path) ?? Assembly.LoadFrom(path);
            assemblies.Add(assembly);
        }
        catch
        {
            // Best-effort; ignore load failures.
        }
    }

    private static MethodInfo? GetExcelSheetMethod()
    {
        return typeof(IDataManager)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .FirstOrDefault(m => m.Name == "GetExcelSheet"
                && m.IsGenericMethodDefinition
                && m.GetParameters().Length == 0);
    }

    private static bool TryConvertToUInt16(object raw, out ushort value)
    {
        switch (raw)
        {
            case ushort u16:
                value = u16;
                return true;
            case short s16:
                value = s16 >= 0 ? (ushort)s16 : (ushort)0;
                return true;
            case byte u8:
                value = u8;
                return true;
            case sbyte s8:
                value = s8 >= 0 ? (ushort)s8 : (ushort)0;
                return true;
            case int i:
                value = i >= 0 && i <= ushort.MaxValue ? (ushort)i : (ushort)0;
                return true;
            case uint u:
                value = u <= ushort.MaxValue ? (ushort)u : (ushort)0;
                return true;
            case long l:
                value = l >= 0 && l <= ushort.MaxValue ? (ushort)l : (ushort)0;
                return true;
            case ulong ul:
                value = ul <= ushort.MaxValue ? (ushort)ul : (ushort)0;
                return true;
            default:
                value = 0;
                return false;
        }
    }

    private static bool TryGetUInt32(object row, out uint value, params string[] names)
    {
        foreach (var name in names)
        {
            var prop = row.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
            if (prop == null)
            {
                continue;
            }

            var raw = prop.GetValue(row);
            if (raw == null)
            {
                continue;
            }

            if (TryConvertToUInt32(raw, out value))
            {
                return true;
            }
        }

        value = 0;
        return false;
    }

    private static bool TryConvertToUInt32(object raw, out uint value)
    {
        switch (raw)
        {
            case uint u32:
                value = u32;
                return true;
            case int i32:
                value = i32 >= 0 ? (uint)i32 : 0u;
                return true;
            case ushort u16:
                value = u16;
                return true;
            case short s16:
                value = s16 >= 0 ? (uint)s16 : 0u;
                return true;
            case byte u8:
                value = u8;
                return true;
            case sbyte s8:
                value = s8 >= 0 ? (uint)s8 : 0u;
                return true;
            case long l:
                value = l >= 0 && l <= uint.MaxValue ? (uint)l : 0u;
                return true;
            case ulong ul:
                value = ul <= uint.MaxValue ? (uint)ul : 0u;
                return true;
            default:
                value = 0;
                return false;
        }
    }
}
