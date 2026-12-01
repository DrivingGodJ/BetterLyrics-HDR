using BetterLyrics.Core.Interfaces.Providers;
using BetterLyrics.Core.Interfaces.Services;
using CommunityToolkit.Mvvm.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;

namespace BetterLyrics.Core.Tests;

[TestClass]
public sealed class TestBootstrap
{
    [AssemblyInitialize]
    public static void Initialize(TestContext _)
    {
        Ioc.Default.ConfigureServices(new ServiceCollection()
            .AddSingleton<ILocalizationService>(new Localization())
            .AddSingleton<IStringConverterProvider>(new Converter())
            .BuildServiceProvider());
    }

    private sealed class Localization : ILocalizationService
    {
        public string GetLocalizedString(string id) => id;
    }

    private sealed class Converter : IStringConverterProvider
    {
        public string RomajiToKanji(string romaji) => romaji;
    }
}
