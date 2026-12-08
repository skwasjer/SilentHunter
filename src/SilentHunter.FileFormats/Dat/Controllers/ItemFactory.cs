#nullable enable
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using SilentHunter.FileFormats.Extensions;

namespace SilentHunter.FileFormats.Dat.Controllers;

internal class ItemFactory : IItemFactory
{
    /// <inheritdoc />
    public object CreateNewItem(Type type)
    {
        if (type is null)
        {
            throw new ArgumentNullException(nameof(type));
        }

        if (type == typeof(string))
        {
            return string.Empty;
        }

        if (type.IsArray)
        {
            Type elementType = type.GetElementType()!;
            return Array.CreateInstance(elementType, 0);
        }

        // Handle nullable.
        type = Nullable.GetUnderlyingType(type) ?? type;

        object newObject = Activator.CreateInstance(type);
        foreach (FieldInfo fi in type.GetFields(BindingFlags.Public | BindingFlags.Instance))
        {
            Type fieldType = fi.FieldType;
            if (fieldType.IsEnum)
            {
                fi.SetValue(newObject, Enum.GetValues(fieldType).GetValue(0));
                continue;
            }

            if (fieldType.Name.StartsWith("SHUnion"))
            {
            }
            else if (fieldType.IsGenericType)
            {
                // Lists are supported, other generics are not
                if (!fieldType.IsClosedTypeOf(typeof(IList<>)))
                {
                    continue;
                }
            }
            else if (fieldType == typeof(DateTime))
            {
                fi.SetValue(newObject, new DateTime(1939, 1, 1));
                continue;
            }
            else if (!fieldType.IsClass)
            {
                continue;
            }

            fi.SetValue(newObject, CreateNewItem(fi.FieldType));
        }

        return newObject;
    }

    /// <inheritdoc />
    [return: NotNullIfNotNull(nameof(original))]
    public object? CreateNewItem(object? original)
    {
        if (original is null)
        {
            return null;
        }

        Type type = original.GetType();

        if (type == typeof(string))
        {
            return string.Empty;
        }

        if (type.IsArray)
        {
            Type elementType = type.GetElementType()!;
            return Array.CreateInstance(elementType, 0);
        }

        object newObject = Activator.CreateInstance(type);
        Debug.Assert(newObject is not null, $"Create item yields null for {type}");
        foreach (FieldInfo fi in type.GetFields(BindingFlags.Public | BindingFlags.Instance))
        {
            Type fieldType = fi.FieldType;
            if (fieldType.IsGenericType)
            {
                Type[] typeArgs = fieldType.GetGenericArguments();
                if (typeArgs.Length != 1)
                {
                    if (fieldType.Name.StartsWith("SHUnion"))
                    {
                        object union = fi.GetValue(original);
                        object newUnion = ((ICloneable)union).Clone();
                        foreach (PropertyInfo unionFi in fieldType.GetProperties())
                        {
                            if (unionFi.Name == "Type")
                            {
                                var unionType = (Type)unionFi.GetValue(union, null);
                                unionFi.SetValue(newUnion, unionType, null);
                                fi.SetValue(newObject, newUnion);
                                //break;
                            }
                            else if (unionFi.Name == "Value")
                            {
                                // Reset value to default.
                                Type objectType = unionFi.GetValue(union, null).GetType();
                                object instance = Activator.CreateInstance(objectType);
                                Debug.Assert(instance is not null, $"Create item yields null for {type}");
                                unionFi.SetValue(newUnion, instance, null);
                            }
                        }
                    }

                    continue;
                }
            }
            else if (fieldType == typeof(DateTime))
            {
            }
            else if (fieldType is { IsClass: false, IsEnum: false })
            {
                continue;
            }

            object orgFieldValue = fi.GetValue(original);
            if (orgFieldValue is not null)
            {
                if (fieldType == typeof(DateTime))
                {
                    fi.SetValue(newObject, new DateTime(1939, 1, 1));
                }
                else if (fieldType.IsEnum)
                {
                    fi.SetValue(newObject, Enum.GetValues(fieldType).GetValue(0));
                }
                else
                {
                    fi.SetValue(newObject, CreateNewItem(orgFieldValue));
                }
            }
        }

        return newObject!;
    }
}
