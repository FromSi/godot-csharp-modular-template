using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Game.Game.Common.Service;

/// <summary>
/// A method's first call waits for the runtime to compile it. Entering the game for the first time in a session
/// compiles every method of its screen at once — a pause that grows with the game's code — and each window's first
/// opening some more. <see cref="Run"/> has the methods of an assembly compiled ahead: on a worker thread, while
/// the menu is up.
/// Only compiled — nothing is called, so no state changes and no engine object is touched; a type's static
/// constructor is left to its first real use. Generic methods are compiled at their first use, as before. A method
/// that can't be prepared is skipped: the game compiles it when it is called, as it would without this.
/// </summary>
public static class CodeWarmUp
{
    private const BindingFlags Declared = BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic
        | BindingFlags.Instance | BindingFlags.Static;

    // How many methods were compiled.
    public static int Run(Assembly assembly)
    {
        return Types(assembly).SelectMany(Methods).Count(Prepare);
    }

    private static IEnumerable<Type> Types(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes().Where(IsPlain);
        }
        catch (ReflectionTypeLoadException exception)
        {
            return exception.Types.OfType<Type>().Where(IsPlain);
        }
    }

    private static bool IsPlain(Type type)
    {
        return !type.IsInterface && !type.ContainsGenericParameters;
    }

    private static IEnumerable<MethodBase> Methods(Type type)
    {
        return type.GetMethods(Declared)
            .Concat<MethodBase>(type.GetConstructors(Declared).Where(constructor => !constructor.IsStatic))
            .Where(method => !method.IsAbstract && !method.ContainsGenericParameters);
    }

    private static bool Prepare(MethodBase method)
    {
        try
        {
            RuntimeHelpers.PrepareMethod(method.MethodHandle);

            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
