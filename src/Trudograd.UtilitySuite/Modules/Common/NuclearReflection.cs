using System;
using System.Reflection;

namespace Trudograd.UtilitySuite.Modules.Common
{
    // Small reflection helpers adopted from Trudograd.NuclearEdition (MIT, Albeoris).
    internal static class NuclearReflection
    {
        public static Type RequireNestedType(this Type type, string typeName)
        {
            return type.GetNestedType(typeName, BindingFlags.Public | BindingFlags.NonPublic)
                   ?? throw new NullReferenceException($"Cannot find nested type [{typeName}] in type [{type}].");
        }

        public static Type RequireSingleNestedType(this Type type)
        {
            Type[] types = type.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic);
            if (types.Length == 1) return types[0];
            if (types.Length == 0) throw new NullReferenceException($"Type [{type}] has no nested type.");
            throw new InvalidOperationException($"Type [{type}] has more than one nested type.");
        }

        public static FieldInfo RequireInstanceField(this Type type, string fieldName)
        {
            return type.GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                   ?? throw new NullReferenceException($"Cannot find instance field [{fieldName}] of type [{type}].");
        }

        public static MethodInfo RequireInstanceMethod(this Type type, string methodName)
        {
            return type.GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                   ?? throw new NullReferenceException($"Cannot find instance method [{methodName}] of type [{type}].");
        }
    }
}
