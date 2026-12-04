// Copyright (c) 2019-2026 ReactiveUI Association Incorporated. All rights reserved.
// ReactiveUI Association Incorporated licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using ReactiveMarbles.Extensions.Hosting.WinForms;
#if REACTIVE_SHIM
using ReactiveUI.Reactive.Builder;
#else
using ReactiveUI.Builder;
#endif
using Splat;
using Splat.Microsoft.Extensions.DependencyInjection;

#if REACTIVE_SHIM
namespace ReactiveMarbles.Extensions.Hosting.Reactive.ReactiveUI;
#else
namespace ReactiveMarbles.Extensions.Hosting.ReactiveUI;
#endif

/// <summary>Provides extension methods for configuring ReactiveUI with Microsoft dependency injection in .NET host builders.</summary>
/// <remarks>These extensions enable integration of ReactiveUI's dependency resolution with the
/// Microsoft.Extensions.Hosting infrastructure, allowing applications to use ReactiveUI with standard .NET dependency
/// injection. Methods in this class support both IHostBuilder and IHostApplicationBuilder, as well as mapping the Splat
/// locator to the application's IServiceProvider.</remarks>
public static class HostBuilderReactiveUiExtensions
{
    /// <summary>Provides extension members for this receiver.</summary>
    /// <param name="host">The receiver instance.</param>
    extension(IHost host)
    {
        /// <summary>Configures the dependency resolver for the specified host and invokes a custom container factory action.</summary>
        /// <param name="containerFactory">An action that receives the host's service provider for additional container configuration. Can be null if no
        /// additional configuration is required.</param>
        /// <returns>The original host instance after applying the dependency resolver and invoking the container factory action, or
        /// null if the input host is null.</returns>
        /// <remarks>This method enables integration with the Microsoft dependency resolver and allows for further
        /// customization of the service provider through the specified action. The method does not modify the host instance
        /// itself, but may affect global dependency resolution behavior.</remarks>
        public IHost? MapSplatLocator(Action<IServiceProvider?> containerFactory)
        {
            var c = host?.Services;
            c?.UseMicrosoftDependencyResolver();
            containerFactory?.Invoke(c);
            return host;
        }
    }

    /// <summary>Provides extension members for this receiver.</summary>
    /// <param name="hostBuilder">The receiver instance.</param>
    extension(IHostApplicationBuilder hostBuilder)
    {
        /// <summary>Configures Splat to use the Microsoft dependency resolver within the specified host application builder.</summary>
        /// <returns>The same <see cref="IHostApplicationBuilder"/> instance, configured to use the Microsoft dependency resolver for
        /// Splat.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="hostBuilder"/> is null.</exception>
        /// <remarks>This method enables Splat and ReactiveUI to resolve dependencies using the
        /// Microsoft.Extensions.DependencyInjection container. Call this method during application startup to ensure that
        /// Splat services are registered with the application's dependency injection system.</remarks>
        public IHostApplicationBuilder ConfigureSplatForMicrosoftDependencyResolver()
        {
            _ = hostBuilder ?? throw new ArgumentNullException(nameof(hostBuilder));

            hostBuilder.Services.UseMicrosoftDependencyResolver();
            hostBuilder.Services.TryAddEnumerable(
                ServiceDescriptor.Singleton<IWinFormsService>(new ReactiveUiWinFormsService()));
            var reactiveUiBuilder = AppLocator.CurrentMutable.CreateReactiveUIBuilder()
                .WithRegistration(static r => r.InitializeSplat())
#if REACTIVE_SHIM
                .WithPlatformModule<global::ReactiveUI.Reactive.Winforms.Registrations>();
#else
                .WithPlatformModule<global::ReactiveUI.Winforms.Registrations>();
#endif
            _ = reactiveUiBuilder.BuildApp();
            return hostBuilder;
        }
    }

    /// <summary>Provides extension members for this receiver.</summary>
    /// <param name="hostBuilder">The receiver instance.</param>
    extension(IHostBuilder hostBuilder)
    {
        /// <summary>Configures the specified host builder to use the Microsoft dependency resolver with Splat and initializes ReactiveUI integration for WinForms applications.</summary>
        /// <returns>The same <see cref="IHostBuilder"/> instance so that additional configuration calls can be chained.</returns>
        /// <remarks>This method enables Splat to use the Microsoft dependency injection container and sets up
        /// ReactiveUI for WinForms. Call this method before building the host to ensure that Splat and ReactiveUI services
        /// are available throughout the application.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IHostBuilder ConfigureSplatForMicrosoftDependencyResolver() =>
            hostBuilder.ConfigureServices(static (serviceCollection) =>
            {
                serviceCollection.UseMicrosoftDependencyResolver();
                serviceCollection.TryAddEnumerable(
                    ServiceDescriptor.Singleton<IWinFormsService>(new ReactiveUiWinFormsService()));
                var reactiveUiBuilder = AppLocator.CurrentMutable.CreateReactiveUIBuilder()
                    .WithRegistration(static r => r.InitializeSplat())
#if REACTIVE_SHIM
                    .WithPlatformModule<global::ReactiveUI.Reactive.Winforms.Registrations>();
#else
                    .WithPlatformModule<global::ReactiveUI.Winforms.Registrations>();
#endif
                _ = reactiveUiBuilder.BuildApp();
            });
    }
}
