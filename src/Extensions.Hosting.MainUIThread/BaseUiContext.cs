// Copyright (c) 2019-2026 ReactiveUI Association Incorporated. All rights reserved.
// ReactiveUI Association Incorporated licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace ReactiveMarbles.Extensions.Hosting.UiThread;

/// <inheritdoc />
[DebuggerDisplay("Running = {IsRunning}, Lifetime linked = {IsLifetimeLinked}")]
public class BaseUiContext : IUiContext
{
    /// <inheritdoc />
    public bool IsLifetimeLinked { get; set; }

    /// <inheritdoc />
    public bool IsRunning { get; set; }
}
