// Copyright (c) 2019-2026 ReactiveUI Association Incorporated. All rights reserved.
// ReactiveUI Association Incorporated licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;

#if REACTIVE_SHIM
namespace ReactiveMarbles.Extensions.Hosting.Reactive.Plugins.Internals;
#else
namespace ReactiveMarbles.Extensions.Hosting.Plugins.Internals;
#endif

/// <summary>Provides functionality for loading and managing assemblies in a custom context, enabling isolation and control over assembly loading behavior.</summary>
/// <param name="name">The name that uniquely identifies the assembly load context. This value is used for diagnostic and identification
/// purposes and can be null or empty.</param>
/// <remarks>AssemblyLoadContext allows applications to load assemblies into isolated contexts, which can be
/// useful for plugin architectures, unloading assemblies, or resolving assembly version conflicts. Each context
/// maintains its own set of loaded assemblies and can customize how assemblies and unmanaged libraries are resolved.
/// The default context is used for most application assemblies, while additional contexts can be created for advanced
/// scenarios.</remarks>
[DebuggerDisplay("{Name,nq}")]
public class AssemblyLoadContext(string name)
{
    /// <summary>Gets the default assembly load context for the application domain.</summary>
    /// <remarks>The default context is used to load assemblies that are part of the application or shared
    /// framework. Assemblies loaded into the default context are visible to all code in the application domain. Use
    /// this property to access the standard assembly loading behavior provided by .NET.</remarks>
    public static AssemblyLoadContext Default { get; } = new("default");

    /// <summary>Gets the assemblies that are loaded into the current application domain.</summary>
    public static IEnumerable<Assembly> Assemblies => AppDomain.CurrentDomain.GetAssemblies();

    /// <summary>Gets the name associated with the current instance.</summary>
    public string Name { get; } = name;

    /// <summary>Loads an assembly from the specified file path.</summary>
    /// <param name="assemblyPath">The path to the assembly file to load. The path must be a valid file system path to a managed assembly file.</param>
    /// <returns>The loaded assembly represented by the specified file path.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="assemblyPath"/> is null or whitespace.</exception>
    /// <remarks>The assembly is loaded from the supplied path so plug-ins discovered outside the application's
    /// trusted assembly probing paths remain loadable.</remarks>
    public static Assembly LoadFromAssemblyPath(string assemblyPath)
    {
        var validAssemblyPath = !string.IsNullOrWhiteSpace(assemblyPath)
            ? assemblyPath
            : throw new ArgumentException("The assembly path cannot be null or whitespace.", nameof(assemblyPath));
        var fullPath = Path.GetFullPath(validAssemblyPath);
#if NETFRAMEWORK
        return Assembly.Load(AssemblyName.GetAssemblyName(fullPath));
#else
        return System.Runtime.Loader.AssemblyLoadContext.Default.LoadFromAssemblyPath(fullPath);
#endif
    }

    /// <summary>Loads an assembly given its display name.</summary>
    /// <param name="assemblyName">The assembly name object that specifies the display name of the assembly to load. Cannot be null.</param>
    /// <returns>The loaded assembly represented by the specified display name.</returns>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="assemblyName"/> is null.</exception>
    /// <remarks>This method loads the assembly into the current load context. If the assembly has already
    /// been loaded, the existing assembly is returned.</remarks>
    public Assembly LoadFromAssemblyName(AssemblyName assemblyName)
    {
        _ = assemblyName ?? throw new ArgumentNullException(nameof(assemblyName));

        // Attempt to load the assembly, using the same ordering as static load, in the current load context.
        return Load(assemblyName);
    }

    /// <summary>Loads an unmanaged dynamic-link library (DLL) from the specified absolute path.</summary>
    /// <param name="dllPath">The absolute path to the unmanaged DLL to load. Cannot be null or empty.</param>
    /// <returns>A handle to the loaded unmanaged DLL. Returns <see cref="IntPtr.Zero"/> if the library could not be loaded.</returns>
    /// <remarks>This method is intended to be called by derived classes to provide custom logic for loading
    /// unmanaged libraries. The caller is responsible for ensuring that the specified path points to a valid and
    /// compatible DLL.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected static IntPtr LoadUnmanagedDllFromPath(string dllPath) => IntPtr.Zero;

    /// <summary>Loads the assembly with the specified name.</summary>
    /// <param name="assemblyName">The name of the assembly to load. Cannot be null.</param>
    /// <returns>The loaded assembly, or null if the assembly cannot be found.</returns>
    /// <remarks>Override this method to implement custom assembly loading logic in a derived class.</remarks>
    protected virtual Assembly Load(AssemblyName assemblyName) => null!;

    /// <summary>Loads the specified unmanaged DLL into the process address space.</summary>
    /// <param name="unmanagedDllName">The name of the unmanaged DLL to load. This should not include the file extension or path.</param>
    /// <returns>A handle to the loaded DLL if successful; otherwise, <see cref="IntPtr.Zero"/>.</returns>
    /// <remarks>Override this method to provide custom logic for loading unmanaged libraries when resolving
    /// native dependencies. The default implementation returns <see cref="IntPtr.Zero"/>, indicating that the DLL could
    /// not be loaded.</remarks>
    protected virtual IntPtr LoadUnmanagedDll(string unmanagedDllName) => IntPtr.Zero;
}
