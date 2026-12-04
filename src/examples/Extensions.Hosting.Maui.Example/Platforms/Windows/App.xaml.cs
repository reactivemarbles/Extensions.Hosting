// Copyright (c) 2019-2026 ReactiveUI Association Incorporated. All rights reserved.
// ReactiveUI Association Incorporated licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace Extensions.Hosting.Maui.Example.WinUI;

/// <summary>Provides application-specific behavior to supplement the default Application class.</summary>
[DebuggerDisplay("Theme = {RequestedTheme}")]
public partial class App : MauiWinUIApplication
{
    /// <summary>Initializes a new instance of the <see cref="App"/> class.</summary>
    public App() => InitializeComponent();

    /// <summary>Creates the maui application.</summary>
    /// <returns>A MauiApp.</returns>
    protected override MauiApp CreateMauiApp() => MauiProgram.GetMauiApp();
}
