// Copyright (c) 2019-2026 ReactiveUI Association Incorporated. All rights reserved.
// ReactiveUI Association Incorporated licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Xml;
using System.Xml.Linq;
using System.Xml.XPath;
using Microsoft.Extensions.Logging;
using ReactiveMarbles.Extensions.Logging.Log4Net.Entities;
using ReactiveMarbles.Extensions.Logging.Log4Net.Extensions;
using ReactiveMarbles.Extensions.Logging.Log4Net.Scope;
using Hierarchy = log4net.Repository.Hierarchy.Hierarchy;
using ILoggerRepository = log4net.Repository.ILoggerRepository;
using LogException = log4net.Core.LogException;
using LogManager = log4net.LogManager;
using XmlConfigurator = log4net.Config.XmlConfigurator;

namespace ReactiveMarbles.Extensions.Logging;

/// <summary>The log4net provider class.</summary>
/// <seealso cref="ILoggerProvider" />
[DebuggerDisplay("Repository = {_loggerRepository.Name,nq}")]
public class Log4NetProvider : ILoggerProvider, ISupportExternalScope
{
    /// <summary>The loggers collection.</summary>
    private readonly ConcurrentDictionary<string, Log4NetLogger> _loggers = new();

    /// <summary>The log4net repository.</summary>
    private readonly ILoggerRepository _loggerRepository;

    /// <summary>The provider options.</summary>
    private readonly Log4NetProviderOptions _options;

    /// <summary>Prevents to dispose the object more than single time.</summary>
    private int _disposedValue;

    /// <summary>Initializes a new instance of the <see cref="Log4NetProvider"/> class.</summary>
    public Log4NetProvider()
        : this(new Log4NetProviderOptions())
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Log4NetProvider"/> class.</summary>
    /// <param name="log4NetConfigFileName">The log4NetConfigFile.</param>
    public Log4NetProvider(string log4NetConfigFileName)
        : this(new Log4NetProviderOptions(log4NetConfigFileName))
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Log4NetProvider"/> class.</summary>
    /// <param name="options">The options.</param>
    /// <exception cref="ArgumentNullException">options.</exception>
    /// <exception cref="NotSupportedException">Wach cannot be true when you are overwriting config file values with values from configuration section.</exception>
    public Log4NetProvider(Log4NetProviderOptions options)
    {
        _options = ValidateOptions(options);

        var loggingAssembly = GetLoggingReferenceAssembly();

        _loggerRepository = CreateLoggerRepository(loggingAssembly);
        ConfigureLog4NetLibrary();
    }

    /// <summary>Finalizes an instance of the <see cref="Log4NetProvider"/> class.</summary>
    ~Log4NetProvider()
    {
        Dispose(false);
    }

    /// <summary>Gets the external logging scope provider.</summary>
    /// <remarks>
    /// Reading the offical logging implementations, it seems like we need to handle the case that this might never be set.
    /// We handle it with a NullScopeProvider instead of null checks, to make the process of implementing interfaces like
    /// <see cref="ILog4NetLoggingEventFactory"/> less error prone for consumers.
    /// </remarks>
    public IExternalScopeProvider ExternalScopeProvider { get; private set; } = NullScopeProvider.Instance;

    /// <summary>Creates the logger.</summary>
    /// <returns>An instance of the <see cref="ILogger"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ILogger CreateLogger() =>
        CreateLogger(_options.Name ?? string.Empty);

    /// <summary>Creates the logger.</summary>
    /// <param name="categoryName">The category name.</param>
    /// <returns>An instance of the <see cref="ILogger"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ILogger CreateLogger(string categoryName) =>
#if NET5_0_OR_GREATER
        _loggers.GetOrAdd(categoryName, static (name, provider) => provider.CreateLoggerImplementation(name), this);
#else
        _loggers.TryGetValue(categoryName, out var logger) ? logger : _loggers.GetOrAdd(categoryName, CreateLoggerImplementation);
#endif

    /// <summary>Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources.</summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Sets the external scope provider to be used for logging operations.</summary>
    /// <param name="scopeProvider">The external scope provider that supplies scope information for log entries. Can be null to disable external
    /// scoping.</param>
    /// <remarks>Use this method to configure how scope information is managed and included in log messages.
    /// Setting the scope provider to null disables external scoping support.</remarks>
    public void SetScopeProvider(IExternalScopeProvider scopeProvider) => ExternalScopeProvider = scopeProvider;

    /// <summary>Releases unmanaged and - optionally - managed resources.</summary>
    /// <param name="disposing"><c>true</c> to release both managed and unmanaged resources; <c>false</c> to release only unmanaged resources.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (Interlocked.Exchange(ref _disposedValue, 1) != 0 || !disposing)
        {
            return;
        }

        _loggerRepository.Shutdown();
        _loggers.Clear();
    }

    /// <summary>Ensures that the provided option combinations are valid.</summary>
    /// <param name="options">The options to validate.</param>
    /// <returns>The validated options.</returns>
    /// <exception cref="NotSupportedException">
    /// Throws when the Watch option is set and there are properties to override.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// Throws when the options parameter is null.
    /// </exception>
    private static Log4NetProviderOptions ValidateOptions(Log4NetProviderOptions options)
    {
        _ = options ?? throw new ArgumentNullException(nameof(options));

        if (options.Watch
            && options.PropertyOverrides.Count > 0)
        {
            throw new NotSupportedException("Wach cannot be true when you are overwriting config file values with values from configuration section.");
        }

        return options;
    }

    /// <summary>Updates configuration nodes overriding values if required.</summary>
    /// <param name="configXmlDocument">The configuration file XML document.</param>
    /// <param name="overridingNodes">The overriding values available.</param>
    /// <returns>An <see cref="XmlDocument"/> within the overriding values replaced.</returns>
    private static XmlDocument UpdateNodesWithOverridingValues(XmlDocument configXmlDocument, IEnumerable<NodeInfo> overridingNodes)
    {
        var configDocument = configXmlDocument.ToXDocument();
        foreach (var nodeInfo in overridingNodes)
        {
            var node = configDocument.XPathSelectElement(nodeInfo.XPath!);
            if (node is null)
            {
                continue;
            }

            if (nodeInfo.NodeContent is not null)
            {
                node.Value = nodeInfo.NodeContent;
            }

            AddOrUpdateAttributes(node, nodeInfo);
        }

        return configDocument.ToXmlDocument();
    }

    /// <summary>Adds or updates the attributes specified in the node information.</summary>
    /// <param name="node">The node.</param>
    /// <param name="nodeInfo">The node information.</param>
    private static void AddOrUpdateAttributes(XElement node, NodeInfo nodeInfo)
    {
        foreach (var attribute in nodeInfo.Attributes)
        {
            XAttribute? nodeAttribute = null;
            foreach (var candidateAttribute in node.Attributes())
            {
                if (!candidateAttribute.Name.LocalName.Equals(attribute.Key, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                nodeAttribute = candidateAttribute;
                break;
            }

            if (nodeAttribute is not null)
            {
                nodeAttribute.Value = attribute.Value;
                continue;
            }

            node.SetAttributeValue(attribute.Key, attribute.Value);
        }
    }

    /// <summary>Parses log4net config file.</summary>
    /// <param name="filename">The filename.</param>
    /// <returns>The <see cref="XmlElement"/> with the log4net XML element.</returns>
    private static XmlDocument ParseLog4NetConfigFile(string filename)
    {
        using var stream = File.OpenRead(filename);
        var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, };

        var log4netConfig = new XmlDocument { XmlResolver = null, };
        using var reader = XmlReader.Create(stream, settings);
        log4netConfig.Load(reader);
        return log4netConfig;
    }

    /// <summary>Creates the logger implementation.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The <see cref="Log4NetLogger"/> instance.</returns>
    private Log4NetLogger CreateLoggerImplementation(string name)
    {
        var loggerOptions = new Log4NetProviderOptions
        {
            Name = name,
            LoggerRepository = _loggerRepository.Name,
            OverrideCriticalLevelWith = _options.OverrideCriticalLevelWith ?? string.Empty,
            LoggingEventFactory = _options.LoggingEventFactory ?? new Log4NetLoggingEventFactory(),
            LogLevelTranslator = _options.LogLevelTranslator ?? new Log4NetLogLevelTranslator(),
        };

        return new(loggerOptions, ExternalScopeProvider);
    }

    /// <summary>Gets the current executing assembly considering the target framework.</summary>
    /// <returns>The assembly to be used as the reference logging assembly.</returns>
    private Assembly GetLoggingReferenceAssembly() => _options.ConfigurationAssembly ?? typeof(Log4NetProvider).Assembly;

    /// <summary>Configures the log4net library using the available configuration data.</summary>
    private void ConfigureLog4NetLibrary()
    {
        if (_options.UseWebOrAppConfig)
        {
            _ = XmlConfigurator.Configure(_loggerRepository);
            return;
        }

        if (_options.ExternalConfigurationSetup)
        {
            return;
        }

        var fileNamePath = CreateLog4NetFilePath();
        if (_options.Watch)
        {
            _ = XmlConfigurator.ConfigureAndWatch(_loggerRepository, new(fileNamePath));
            return;
        }

        var configXml = ParseLog4NetConfigFile(fileNamePath);
        if (_options.PropertyOverrides.Count > 0)
        {
            configXml = UpdateNodesWithOverridingValues(configXml, _options.PropertyOverrides);
        }

        _ = XmlConfigurator.Configure(_loggerRepository, configXml.DocumentElement!);
    }

    /// <summary>Creates the log4net.config file path.</summary>
    /// <returns>The full path to the log4net.config file.</returns>
    private string CreateLog4NetFilePath()
    {
        var fileNamePath = _options.Log4NetConfigFileName ?? string.Empty;
        if (!Path.IsPathRooted(fileNamePath))
        {
            fileNamePath = Path.Combine(AppContext.BaseDirectory, fileNamePath);
        }

        return Path.GetFullPath(fileNamePath);
    }

    /// <summary>Gets or creates the logger repository using the given assembly.</summary>
    /// <param name="assembly">The assembly to be used to create the repository.</param>
    /// <returns>The repository used by this provider.</returns>
    private ILoggerRepository CreateLoggerRepository(Assembly assembly)
    {
        var repositoryType = typeof(Hierarchy);
        var repositoryName = _options.LoggerRepository;

        if (repositoryName is not { Length: > 0 })
        {
            return LogManager.CreateRepository(assembly, repositoryType);
        }

        try
        {
            return LogManager.GetRepository(repositoryName);
        }
        catch (LogException)
        {
            return LogManager.CreateRepository(repositoryName, repositoryType);
        }
    }
}
