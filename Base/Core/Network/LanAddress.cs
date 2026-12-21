//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-16
// Desc: 局域网地址：挑本机网卡，拆分填进来的地址和端口
//---

using System;
using System.Collections.Generic;
using System.Net.NetworkInformation;
using System.Text;

namespace MyGame
{

    /// <summary>
    /// 局域网地址。各游戏都用这一份：挑本机地址、显示房主地址、解析客人填的地址。
    /// </summary>
    public static class LanAddress
    {

        /// <summary>本机局域网地址，优先 WiFi，避开蜂窝、VPN 和虚拟机网卡。没有就写回环。</summary>
        public static string LocalIp()
        {
            var addresses = LocalIps();
            return addresses.Count > 0 ? addresses[0] : "127.0.0.1";
        }

        /// <summary>本机地址带上端口，给客人照着填。</summary>
        /// <param name="port">房主监听的端口。</param>
        /// <returns>地址和端口。</returns>
        public static string LocalAddress(int port)
        {
            return LocalIp() + ":" + port;
        }

        /// <summary>
        /// 本机可用的局域网地址，按可信程度从高到低排。
        /// Android 上会同时看到 wlan0、rmnet（蜂窝）、tun（VPN）、p2p 等网卡，
        /// 不能按枚举顺序取第一个，否则会把手机数据地址当房主地址。
        /// </summary>
        public static List<string> LocalIps()
        {
            var list = new List<KeyValuePair<int, string>>(4);
            try
            {
                var nics = NetworkInterface.GetAllNetworkInterfaces();
                for (var i = 0; i < nics.Length; i++)
                {
                    var nic = nics[i];
                    if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                        nic.OperationalStatus == OperationalStatus.Down)
                    {
                        continue;
                    }

                    var nicScore = NicScore(nic);
                    var addresses = nic.GetIPProperties().UnicastAddresses;
                    for (var j = 0; j < addresses.Count; j++)
                    {
                        var address = addresses[j].Address;
                        if (address.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)
                        {
                            continue;
                        }

                        var text = address.ToString();
                        var addressScore = AddressScore(text);
                        if (addressScore == int.MinValue)
                        {
                            continue;
                        }

                        list.Add(new KeyValuePair<int, string>(nicScore + addressScore, text));
                    }
                }
            }
            catch (Exception)
            {
            }

            list.Sort((left, right) =>
            {
                if (left.Key != right.Key)
                {
                    return right.Key.CompareTo(left.Key);
                }

                return string.CompareOrdinal(left.Value, right.Value);
            });

            var result = new List<string>(list.Count);
            for (var i = 0; i < list.Count; i++)
            {
                if (!result.Contains(list[i].Value))
                {
                    result.Add(list[i].Value);
                }
            }

            return result;
        }

        /// <summary>
        /// 拆开客人填的地址。可以带端口，也容忍中文冒号、句号、空格和“地址”前缀。
        /// </summary>
        /// <param name="text">输入的文本。</param>
        /// <param name="defaultPort">没写端口时用的端口。</param>
        /// <param name="host">拆出的地址。</param>
        /// <param name="port">拆出的端口。</param>
        /// <returns>填了地址时为 true。</returns>
        public static bool Parse(string text, int defaultPort, out string host, out int port)
        {
            host = "";
            port = defaultPort;
            if (text == null)
            {
                return false;
            }

            var builder = new StringBuilder(text.Length);
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                if (char.IsWhiteSpace(c))
                {
                    continue;
                }

                if (c == '：')
                {
                    builder.Append(':');
                }
                else if (c == '。')
                {
                    builder.Append('.');
                }
                else
                {
                    builder.Append(c);
                }
            }

            var value = builder.ToString();
            if (value.StartsWith("地址", StringComparison.Ordinal))
            {
                value = value.Substring(2);
            }

            value = value.TrimStart(':');
            if (value.Length == 0)
            {
                return false;
            }

            var colon = value.LastIndexOf(':');
            if (colon > 0 && int.TryParse(value.Substring(colon + 1), out var parsed) &&
                parsed > 0 && parsed < 65536)
            {
                port = parsed;
                value = value.Substring(0, colon);
            }

            if (value.Length == 0)
            {
                return false;
            }

            host = value;
            return true;
        }

        /// <summary>网卡可信度。WiFi 最高，蜂窝、VPN、虚拟网卡扣分。</summary>
        private static int NicScore(NetworkInterface nic)
        {
            var score = nic.OperationalStatus == OperationalStatus.Up ? 10 : 0;
            var name = (nic.Name ?? "").ToLowerInvariant();
            var desc = (nic.Description ?? "").ToLowerInvariant();
            if (nic.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 ||
                name.Contains("wlan") || name.Contains("wifi") || name.StartsWith("wl") ||
                desc.Contains("wireless") || desc.Contains("wi-fi"))
            {
                score += 50;
            }
            else if (nic.NetworkInterfaceType == NetworkInterfaceType.Ethernet ||
                name.StartsWith("eth") || name.StartsWith("en"))
            {
                score += 30;
            }

            if (name.Contains("rmnet") || name.Contains("ccmni") || name.Contains("radio") ||
                name.Contains("pdp") || name.Contains("cellular") || name.Contains("wwan"))
            {
                score -= 100;
            }

            if (name.Contains("p2p"))
            {
                score -= 90;
            }

            if (name.Contains("tun") || name.Contains("tap") || name.Contains("ppp") ||
                name.Contains("vpn") || name.Contains("wg") || name.Contains("tailscale"))
            {
                score -= 90;
            }

            if (name == "lo" || name.Contains("dummy") || name.Contains("ifb"))
            {
                score -= 120;
            }

            if (name.Contains("docker") || name.Contains("veth") || name.Contains("virbr") ||
                name.Contains("vmnet") || name.Contains("vboxnet") || name.Contains("br-"))
            {
                score -= 80;
            }

            return score;
        }

        /// <summary>地址可信度。私有局域网地址优先，回环、链路本地、CGNAT 和其它返回 int.MinValue 表示不用。</summary>
        private static int AddressScore(string text)
        {
            var parts = text.Split('.');
            if (parts.Length != 4)
            {
                return int.MinValue;
            }

            if (!int.TryParse(parts[0], out var a) || !int.TryParse(parts[1], out var b))
            {
                return int.MinValue;
            }

            if (a == 0 || a == 127 || a >= 224)
            {
                return int.MinValue;
            }

            if (a == 169 && b == 254)
            {
                return int.MinValue;
            }

            if (a == 100 && b >= 64 && b <= 127)
            {
                return int.MinValue;
            }

            if (a == 192 && b == 168)
            {
                return 30;
            }

            if (a == 10 || (a == 172 && b >= 16 && b <= 31))
            {
                return 20;
            }

            return 5;
        }
    }
}
