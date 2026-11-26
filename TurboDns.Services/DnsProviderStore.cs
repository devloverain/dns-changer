using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using TurboDns.Models;

namespace TurboDns.Services;

public static class DnsProviderStore
{
	public static string GetDirectory()
	{
		return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DnsChanger");
	}

	private static string GetLegacyDirectory()
	{
		return AppDomain.CurrentDomain.BaseDirectory;
	}

	public static string GetFilePath()
	{
		return Path.Combine(GetDirectory(), "dns-providers.json");
	}

	public static List<DnsProvider> Load()
	{
		string filePath = GetFilePath();
		string text = Path.Combine(GetLegacyDirectory(), "dns-providers.json");
		if (!File.Exists(filePath) && File.Exists(text))
		{
			Directory.CreateDirectory(GetDirectory());
			File.Copy(text, filePath, overwrite: true);
		}
		if (!File.Exists(filePath))
		{
			Directory.CreateDirectory(GetDirectory());
			List<DnsProvider> defaultProviders = GetDefaultProviders();
			Save(defaultProviders);
			return defaultProviders;
		}
		return JsonSerializer.Deserialize<List<DnsProvider>>(File.ReadAllText(filePath), new JsonSerializerOptions
		{
			PropertyNameCaseInsensitive = true
		}) ?? new List<DnsProvider>();
	}

	public static void Save(List<DnsProvider> providers)
	{
		string filePath = GetFilePath();
		Directory.CreateDirectory(GetDirectory());
		string contents = JsonSerializer.Serialize(providers, new JsonSerializerOptions
		{
			WriteIndented = true
		});
		File.WriteAllText(filePath, contents);
	}

	private static List<DnsProvider> GetDefaultProviders()
	{
		return new List<DnsProvider>
		{
			new DnsProvider
			{
				Name = "Google DNS",
				Servers = new List<string> { "8.8.8.8", "8.4.4.8" },
				IsPinned = true
			},
			new DnsProvider
			{
				Name = "Cloudflare",
				Servers = new List<string> { "1.1.1.1", "1.0.0.1" },
				IsPinned = true
			},
			new DnsProvider
			{
				Name = "OpenDNS",
				Servers = new List<string> { "208.67.222.222", "208.67.220.220" }
			},
			new DnsProvider
			{
				Name = "Quad9",
				Servers = new List<string> { "9.9.9.9", "149.112.112.112" }
			},
			new DnsProvider
			{
				Name = "Electro DNS",
				Servers = new List<string> { "78.157.42.100", "78.157.42.101" }
			},
			new DnsProvider
			{
				Name = "Shecan",
				Servers = new List<string> { "178.22.122.100", "185.51.200.2" }
			}
		};
	}
}
