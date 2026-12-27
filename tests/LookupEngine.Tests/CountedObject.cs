using System.Reflection;
using System.Reflection.Emit;

namespace LookupEngine.Tests;

/// <summary>
///     Represents an object that counts the calls of its property getters.
/// </summary>
public abstract class CountedObject
{
    private int _getterCalls;

    /// <summary>
    ///     Creates an object of a type that declares the specified number of <see cref="int" /> properties.
    /// </summary>
    /// <remarks>The properties have the names <c>Property0</c>, <c>Property1</c>, and so on. A getter returns the number of the calls so far.</remarks>
    public static CountedObject Create(int propertyCount)
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("CountedAssembly"), AssemblyBuilderAccess.Run);
        var type = assembly.DefineDynamicModule("CountedModule").DefineType("CountedType", TypeAttributes.Public, typeof(CountedObject));
        var countMethod = typeof(CountedObject).GetMethod(nameof(CountGetterCall), BindingFlags.NonPublic | BindingFlags.Instance)!;

        for (var i = 0; i < propertyCount; i++)
        {
            var getter = type.DefineMethod($"get_Property{i}", MethodAttributes.Public | MethodAttributes.SpecialName, typeof(int), Type.EmptyTypes);
            var generator = getter.GetILGenerator();
            generator.Emit(OpCodes.Ldarg_0);
            generator.Emit(OpCodes.Call, countMethod);
            generator.Emit(OpCodes.Ret);

            type.DefineProperty($"Property{i}", PropertyAttributes.None, typeof(int), null).SetGetMethod(getter);
        }

        return (CountedObject)Activator.CreateInstance(type.CreateType())!;
    }

    public int GetGetterCalls()
    {
        return _getterCalls;
    }

    protected int CountGetterCall()
    {
        return ++_getterCalls;
    }
}
