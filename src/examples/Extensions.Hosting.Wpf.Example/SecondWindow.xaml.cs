// Copyright (c) 2019-2026 ReactiveUI Association Incorporated. All rights reserved.
// ReactiveUI Association Incorporated licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace Extensions.Hosting.Wpf.Example;

/// <summary>Interaction logic for SecondWindow.xaml.</summary>
[DebuggerDisplay("Title = {Title,nq}")]
public partial class SecondWindow
{
    /// <summary>Initializes a new instance of the <see cref="SecondWindow"/> class.</summary>
    public SecondWindow() => InitializeComponent();
}
