using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Management;
using System.Security.Principal;
using Microsoft.Win32;

namespace TurboDns.Services;

public static class DnsService
{
	public static List<string> GetCurrentDnsServers()
	{
		HashSet<string> hashSet = new HashSet<string>();
		foreach (ManagementObject item2 in new ManagementObjectSearcher("SELECT DNSServerSearchOrder FROM Win32_NetworkAdapterConfiguration WHERE IPEnabled = TRUE").Get())
		{
			if (item2["DNSServerSearchOrder"] is string[] array)
			{
				string[] array2 = array;
				foreach (string item in array2)
				{
					hashSet.Add(item);
				}
			}
		}
		return hashSet.ToList();
	}

	public static bool SetDnsServers(IEnumerable<string> servers)
	{
		string[] array = servers.Where((string s) => !string.IsNullOrWhiteSpace(s)).ToArray();
		if (array.Length == 0)
		{
			return false;
		}
		if (SetDnsServersNetsh(array))
		{
			return true;
		}
		ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("SELECT * FROM Win32_NetworkAdapterConfiguration WHERE IPEnabled = TRUE");
		bool result = false;
		foreach (ManagementObject item in managementObjectSearcher.Get())
		{
			try
			{
				if (item.InvokeMethod("SetDNSServerSearchOrder", new object[1] { array }) is ManagementBaseObject managementBaseObject)
				{
					object obj = managementBaseObject["ReturnValue"];
					if (obj is uint && (uint)obj == 0)
					{
						result = true;
					}
				}
			}
			catch
			{
			}
		}
		return result;
	}

	public static bool ResetDnsToDhcp(bool flushDnsAfter = true)
	{
		bool flag = ResetDnsNetshToDhcp();
		if (!flag)
		{
			flag = ResetDnsWmiToDhcp();
		}
		if (flushDnsAfter)
		{
			FlushDnsCache();
		}
		return flag;
	}

	public static bool FlushDnsCache()
	{
		if (RunProcess("ipconfig", "/flushdns", 5000))
		{
			return true;
		}
		return RunProcess("powershell", "-NoProfile -ExecutionPolicy Bypass -Command \"Clear-DnsClientCache\"", 5000);
	}

	public static bool HasAnyStaticDnsConfigured()
	{
		bool flag = false;
		try
		{
			foreach (ManagementObject item in new ManagementObjectSearcher("SELECT GUID FROM Win32_NetworkAdapter WHERE NetEnabled = TRUE").Get())
			{
				string text = item["GUID"] as string;
				if (!string.IsNullOrWhiteSpace(text))
				{
					flag = true;
					if (HasStaticDnsInRegistryForInterfaceGuid(text))
					{
						return true;
					}
				}
			}
		}
		catch
		{
			return true;
		}
		return !flag;
	}

	public static bool IsAdministrator()
	{
		return new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);
	}

	private static bool SequenceEqualIgnoreOrder(IEnumerable<string> a, IEnumerable<string> b)
	{
		string[] array = a.OrderBy((string x) => x).ToArray();
		string[] array2 = b.OrderBy((string x) => x).ToArray();
		if (array.Length != array2.Length)
		{
			return false;
		}
		for (int num = 0; num < array.Length; num++)
		{
			if (!string.Equals(array[num], array2[num], StringComparison.OrdinalIgnoreCase))
			{
				return false;
			}
		}
		return true;
	}

	private static bool SetDnsServersNetsh(IReadOnlyList<string> servers)
	{
		ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("SELECT NetConnectionID FROM Win32_NetworkAdapter WHERE NetEnabled = TRUE");
		bool result = false;
		foreach (ManagementObject item in managementObjectSearcher.Get())
		{
			string text = item["NetConnectionID"] as string;
			if (string.IsNullOrWhiteSpace(text))
			{
				continue;
			}
			RunNetsh("interface ipv4 delete dnsservers name=\"" + text + "\" all");
			string value = servers[0];
			if (RunNetsh($"interface ipv4 set dnsservers name=\"{text}\" static {value} primary"))
			{
				result = true;
				for (int i = 1; i < servers.Count; i++)
				{
					RunNetsh($"interface ipv4 add dnsservers name=\"{text}\" {servers[i]} index={i + 1}");
				}
			}
		}
		return result;
	}

	private static bool ResetDnsNetshToDhcp()
	{
		ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("SELECT NetConnectionID FROM Win32_NetworkAdapter WHERE NetEnabled = TRUE");
		bool result = false;
		foreach (ManagementObject item in managementObjectSearcher.Get())
		{
			string text = item["NetConnectionID"] as string;
			if (!string.IsNullOrWhiteSpace(text))
			{
				bool flag = RunNetsh("interface ipv4 set dnsservers name=\"" + text + "\" dhcp");
				bool flag2 = RunNetsh("interface ipv6 set dnsservers name=\"" + text + "\" dhcp");
				if (flag | flag2)
				{
					result = true;
				}
			}
		}
		return result;
	}

	private static bool ResetDnsWmiToDhcp()
	{
		ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("SELECT * FROM Win32_NetworkAdapterConfiguration WHERE IPEnabled = TRUE");
		bool result = false;
		foreach (ManagementObject item in managementObjectSearcher.Get())
		{
			try
			{
				if (item.InvokeMethod("SetDNSServerSearchOrder", new object[1]) is ManagementBaseObject managementBaseObject)
				{
					object obj = managementBaseObject["ReturnValue"];
					if (obj is uint && (uint)obj == 0)
					{
						result = true;
					}
				}
			}
			catch
			{
			}
		}
		return result;
	}

	private static bool HasStaticDnsInRegistryForInterfaceGuid(string guid)
	{
		string[] array = new string[2]
		{
			"SYSTEM\\CurrentControlSet\\Services\\Tcpip\\Parameters\\Interfaces\\" + guid,
			"SYSTEM\\CurrentControlSet\\Services\\Tcpip6\\Parameters\\Interfaces\\" + guid
		};
		foreach (string name in array)
		{
			try
			{
				using RegistryKey registryKey = Registry.LocalMachine.OpenSubKey(name, writable: false);
				if (registryKey == null || string.IsNullOrWhiteSpace(registryKey.GetValue("NameServer")?.ToString()))
				{
					continue;
				}
				return true;
			}
			catch
			{
			}
		}
		return false;
	}

	private static bool RunNetsh(string args)
	{
		try
		{
			using Process process = Process.Start(new ProcessStartInfo
			{
				FileName = "netsh",
				Arguments = args,
				UseShellExecute = false,
				RedirectStandardOutput = true,
				RedirectStandardError = true,
				CreateNoWindow = true
			});
			if (process == null)
			{
				return false;
			}
			process.WaitForExit(1500);
			return process.ExitCode == 0;
		}
		catch
		{
			return false;
		}
	}

	private static bool RunProcess(string fileName, string arguments, int timeoutMs)
	{
		try
		{
			using Process process = Process.Start(new ProcessStartInfo
			{
				FileName = fileName,
				Arguments = arguments,
				UseShellExecute = false,
				RedirectStandardOutput = true,
				RedirectStandardError = true,
				CreateNoWindow = true
			});
			if (process == null)
			{
				return false;
			}
			process.WaitForExit(timeoutMs);
			return process.ExitCode == 0;
		}
		catch
		{
			return false;
		}
	}
}
