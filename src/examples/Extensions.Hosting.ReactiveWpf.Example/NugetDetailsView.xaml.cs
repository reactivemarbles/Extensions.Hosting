// Copyright (c) 2019-2026 ReactiveUI Association Incorporated. All rights reserved.
// ReactiveUI Association Incorporated licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Windows.Media.Imaging;
using ReactiveUI;

namespace Extensions.Hosting.Reactive.Example;

/// <summary>
/// Second level derived class off ReactiveUserControl which contains the ViewModel property.
/// In our MainWindow when we register the ListBox with the collection of
/// NugetDetailsViewModels if no ItemTemplate has been declared it will search for
/// a class derived off IViewFor NugetDetailsViewModel and show that for the item.
/// </summary>
/// <seealso cref="System.Windows.Markup.IComponentConnector" />
[DebuggerDisplay("Data context = {DataContext}")]
public partial class NugetDetailsView : ReactiveUserControl<NugetDetailsViewModel>
{
    /// <summary>Initializes a new instance of the <see cref="NugetDetailsView"/> class.</summary>
    public NugetDetailsView() => InitializeComponent();

    /// <inheritdoc />
    protected override void OnInitialized(EventArgs e)
    {
        base.OnInitialized(e);
        _ = this.WhenActivated(disposableRegistration =>
        {
            // Our 4th parameter we convert from Url into a BitmapImage.
            // This is an easy way of doing value conversion using ReactiveUI binding.
            _ = this.OneWayBind(
                    ViewModel,
                    static viewModel => viewModel.IconUrl,
                    static view => view.IconImage.Source,
                    static url => url is null ? null : new BitmapImage(url))
                .DisposeWith(disposableRegistration);

            _ = this.OneWayBind(
                    ViewModel,
                    static viewModel => viewModel.Title,
                    static view => view.TitleRun.Text)
                .DisposeWith(disposableRegistration);

            _ = this.OneWayBind(
                    ViewModel,
                    static viewModel => viewModel.Description,
                    static view => view.DescriptionRun.Text)
                .DisposeWith(disposableRegistration);

            _ = this.BindCommand(
                    ViewModel,
                    static viewModel => viewModel.OpenPage,
                    static view => view.OpenButton)
                .DisposeWith(disposableRegistration);
        });
    }
}
