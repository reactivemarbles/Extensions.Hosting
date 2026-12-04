// Copyright (c) 2019-2026 ReactiveUI Association Incorporated. All rights reserved.
// ReactiveUI Association Incorporated licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Reflection;
using System.Runtime.CompilerServices;

#if REACTIVE_SHIM
namespace ReactiveMarbles.Extensions.Hosting.Reactive.Plugins.Internals;
#else
namespace ReactiveMarbles.Extensions.Hosting.Plugins.Internals;
#endif

/// <summary>Provides an isolated assembly load context for loading plugins from a specified directory.</summary>
/// <param name="pluginPath">The file system path to the root directory containing the plugin's assemblies and dependencies. Cannot be null or
/// empty.</param>
/// <param name="name">The unique name for the assembly load context. Used to identify the context within the application.</param>
/// <remarks>PluginLoadContext enables loading and resolving assemblies and unmanaged libraries for plugins
/// without interfering with the default application context. This allows multiple plugins to be loaded with their own
/// dependencies, reducing the risk of version conflicts. Assemblies are resolved relative to the specified plugin
/// path.</remarks>
#if NETFRAMEWORK
internal sealed class PluginLoadContext(string pluginPath, string name) : AssemblyLoadContext(name)
#else
internal sealed class PluginLoadContext(string pluginPath, string name) : System.Runtime.Loader.AssemblyLoadContext(name)
#endif
{
    /// <summary>Stores the resolver value.</summary>
    private readonly AssemblyDependencyResolver _resolver = new(pluginPath);

    /// <summary>Resolves the file system path to the assembly specified by the given assembly name.</summary>
    /// <param name="assemblyName">The assembly name to resolve. Cannot be null.</param>
    /// <returns>The full path to the resolved assembly file, or null if the assembly cannot be found.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal string? ResolveAssemblyPath(AssemblyName assemblyName) =>
        _resolver.ResolveAssemblyToPath(assemblyName);

    /// <summary>Loads an unmanaged library by name through the plugin resolver.</summary>
    /// <param name="unmanagedDllName">The unmanaged library name.</param>
    /// <returns>The loaded library handle, or zero when it cannot be resolved.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal IntPtr LoadUnmanagedLibrary(string unmanagedDllName) =>
        LoadUnmanagedDll(unmanagedDllName);

    /// <summary>Attempts to load an assembly by name without replacing a missing plugin-local assembly with a runtime exception.</summary>
    /// <param name="assemblyName">The assembly name to resolve.</param>
    /// <returns>The loaded assembly, or null when neither the default nor plugin context can resolve it.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Assembly? TryLoadFromAssemblyName(AssemblyName assemblyName) =>
        Load(assemblyName);

    /// <inheritdoc />
#if NETFRAMEWORK
    protected override Assembly Load(AssemblyName assemblyName) =>
#else
    protected override Assembly? Load(AssemblyName assemblyName) =>
#endif
        AssemblyLoadContext.Default.TryGetAssembly(assemblyName, out var alreadyLoadedAssembly)
            ? alreadyLoadedAssembly!
            : LoadAssemblyFromResolvedPath(assemblyName)!;

    /// <inheritdoc />
    protected override IntPtr LoadUnmanagedDll(string unmanagedDllName)
    {
        var libraryPath = _resolver.ResolveUnmanagedDllToPath(unmanagedDllName);
        return libraryPath is null ? IntPtr.Zero : LoadUnmanagedDllFromPath(libraryPath);
    }

    /// <summary>Loads an assembly from the resolved plugin path when one exists.</summary>
    /// <param name="assemblyName">The assembly name to resolve and load.</param>
    /// <returns>The loaded assembly, or null when no plugin-local path exists.</returns>
    private Assembly? LoadAssemblyFromResolvedPath(AssemblyName assemblyName)
    {
        var assemblyPath = ResolveAssemblyPath(assemblyName);
#if NETFRAMEWORK
        return assemblyPath is null ? null : AssemblyLoadContext.LoadFromAssemblyPath(assemblyPath);
#else
        return assemblyPath is null ? null : LoadFromAssemblyPath(assemblyPath);
#endif
    }
}
