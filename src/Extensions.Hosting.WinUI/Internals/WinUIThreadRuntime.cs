// Copyright (c) 2019-2026 ReactiveUI Association Incorporated. All rights reserved.
// ReactiveUI Association Incorporated licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using WinRT;

namespace ReactiveMarbles.Extensions.Hosting.WinUI.Internals;

/// <summary>Provides the production WinUI application-loop runtime.</summary>
internal sealed class WinUIThreadRuntime : IWinUIThreadRuntime
{
    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void InitializeComWrappers() =>
        ComWrappersSupport.InitializeComWrappers();

    /// <inheritdoc />
    public void Start(Action<DispatcherQueue?, SynchronizationContext> initialize)
    {
        ArgumentNullException.ThrowIfNull(initialize);

        Application.Start(_ =>
        {
            var dispatcher = DispatcherQueue.GetForCurrentThread();
            initialize(dispatcher, new DispatcherQueueSynchronizationContext(dispatcher));
        });
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Application GetApplication(IServiceProvider serviceProvider) =>
        serviceProvider.GetRequiredService<Application>();

    /// <inheritdoc />
    public Window CreateWindow(
        IServiceProvider serviceProvider,
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type windowType) =>
        (Window)ActivatorUtilities.CreateInstance(serviceProvider, windowType);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void ActivateWindow(Window window) =>
        window.Activate();
}
