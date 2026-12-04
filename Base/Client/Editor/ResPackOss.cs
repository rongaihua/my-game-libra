//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-04
// Desc: 用 ChatRoom 同一套 OSS 桶、目录和密钥上传资源包
//---

#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using UnityEngine;

namespace MyGame
{
    /// <summary>
    /// 对象存储。密钥来自环境变量，桶、地域、下载域名和目录与 ChatRoom 的 OSS 上传一致。
    /// 组件只在编辑器里加载，不进玩家包。
    /// </summary>
    public sealed class ResPackOss : IDisposable
    {
        /// <summary>
        /// 打开结果。
        /// </summary>
        public enum OpenResult
        {
            /// <summary>
            /// 客户端已就绪。
            /// </summary>
            Ready,

            /// <summary>
            /// 没配密钥，调用方改走上传地址。
            /// </summary>
            NoKeys,

            /// <summary>
            /// 密钥有了，但是客户端建不起来。
            /// </summary>
            Failed
        }

        /// <summary>
        /// 访问密钥环境变量。
        /// </summary>
        private const string EnvId = "OSS_UNITY_ACCESS_KEY_ID";

        /// <summary>
        /// 访问密钥环境变量。
        /// </summary>
        private const string EnvSecret = "OSS_UNITY_ACCESS_KEY_SECRET";

        /// <summary>
        /// 下载域名。
        /// </summary>
        private const string BaseUrl = "https://res-static.inframe.mobi";

        /// <summary>
        /// 对象前缀。
        /// </summary>
        private const string BaseDir = "yin-fu-dao/unity_assets";

        /// <summary>
        /// 桶名。
        /// </summary>
        private const string BucketName = "res-inframe";

        /// <summary>
        /// 地域。
        /// </summary>
        private const string RegionName = "cn-beijing";

        /// <summary>
        /// 组件路径，相对工程。
        /// </summary>
        private const string DllRelative = "Packages/my-game-libra/Base/Client/Editor/ThirdParty/Aliyun.OSS.Core.dll";

        /// <summary>
        /// 已加载的组件。
        /// </summary>
        private static Assembly sAssembly;

        /// <summary>
        /// 客户端。
        /// </summary>
        private object mClient;

        /// <summary>
        /// 客户端类型。
        /// </summary>
        private Type mClientType;

        /// <summary>
        /// 列举过的前缀，避免每个文件都再列一次。
        /// </summary>
        private readonly Dictionary<string, HashSet<string>> mListed = new Dictionary<string, HashSet<string>>();

        /// <summary>
        /// 有密钥就连上 OSS。没有密钥不算失败。
        /// </summary>
        /// <param name="session">连上的会话。没连上时为空。</param>
        /// <returns>打开结果。</returns>
        public static OpenResult TryOpen(out ResPackOss session)
        {
            session = null;
            var id = Environment.GetEnvironmentVariable(EnvId);
            var secret = Environment.GetEnvironmentVariable(EnvSecret);
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(secret))
            {
                Debug.LogWarning("[ResPack] 没有 OSS 密钥，改走上传地址。");
                return OpenResult.NoKeys;
            }

            try
            {
                var created = new ResPackOss();
                if (!created.Connect(id.Trim(), secret.Trim()))
                {
                    return OpenResult.Failed;
                }

                session = created;
                return OpenResult.Ready;
            }
            catch (Exception exception)
            {
                Debug.LogError("[ResPack] OSS 客户端创建失败：" + Describe(exception));
                return OpenResult.Failed;
            }
        }

        /// <summary>
        /// 上传一个文件。对象名是 MD5 加扩展名，远端已有则跳过。
        /// </summary>
        /// <param name="filePath">本地文件。</param>
        /// <param name="remoteDir">桶里的子目录，例如 bundles 或 patches。</param>
        /// <param name="platform">平台名。</param>
        /// <param name="downloadUrl">下载地址。</param>
        /// <returns>上传成功或远端已有时为 true。</returns>
        public bool Upload(string filePath, string remoteDir, string platform, out string downloadUrl)
        {
            downloadUrl = null;
            if (mClient == null || string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            {
                Debug.LogError("[ResPack] OSS 要上传的文件不存在：" + filePath);
                return false;
            }

            if (!ValidDir(remoteDir) || string.IsNullOrEmpty(platform))
            {
                Debug.LogError("[ResPack] OSS 目录或平台无效。");
                return false;
            }

            var md5 = ResPackHash.FileMd5(filePath);
            if (string.IsNullOrEmpty(md5))
            {
                Debug.LogError("[ResPack] OSS 计算 MD5 失败：" + filePath);
                return false;
            }

            var prefix = BaseDir + "/" + remoteDir + "/" + platform;
            var objectName = prefix + "/" + md5 + Path.GetExtension(filePath);
            if (!EnsureListed(prefix))
            {
                return false;
            }

            downloadUrl = BaseUrl + "/" + objectName;
            if (mListed[prefix].Contains(objectName))
            {
                Debug.Log("[ResPack] OSS 已有，跳过 " + objectName);
                return true;
            }

            if (!Put(filePath, objectName))
            {
                downloadUrl = null;
                return false;
            }

            mListed[prefix].Add(objectName);
            Debug.Log("[ResPack] OSS 已上传 " + downloadUrl);
            return true;
        }

        /// <summary>
        /// 会话没有额外要还的东西，客户端跟着编辑器域走。
        /// </summary>
        public void Dispose()
        {
            mClient = null;
        }

        /// <summary>
        /// 用 V4 签名建客户端。
        /// </summary>
        /// <param name="id">访问密钥。</param>
        /// <param name="secret">密钥。</param>
        /// <returns>建好时为 true。</returns>
        private bool Connect(string id, string secret)
        {
            var assembly = LoadAssembly();
            if (assembly == null)
            {
                return false;
            }

            var configType = assembly.GetType("Aliyun.OSS.Common.ClientConfiguration");
            var signatureType = assembly.GetType("Aliyun.OSS.SignatureVersion");
            mClientType = assembly.GetType("Aliyun.OSS.OssClient");
            if (configType == null || signatureType == null || mClientType == null)
            {
                Debug.LogError("[ResPack] OSS 组件里缺少客户端类型。");
                return false;
            }

            var config = Activator.CreateInstance(configType);
            configType.GetProperty("SignatureVersion").SetValue(config, Enum.Parse(signatureType, "V4"));
            var endpoint = "https://oss-" + RegionName + ".aliyuncs.com";
            mClient = Activator.CreateInstance(mClientType, endpoint, id, secret, config);
            mClientType.GetMethod("SetRegion").Invoke(mClient, new object[] { RegionName });
            return true;
        }

        /// <summary>
        /// 列出前缀下已有的对象。同一前缀只列一次。
        /// </summary>
        /// <param name="prefix">对象前缀。</param>
        /// <returns>列完时为 true。</returns>
        private bool EnsureListed(string prefix)
        {
            if (mListed.ContainsKey(prefix))
            {
                return true;
            }

            var keys = new HashSet<string>();
            try
            {
                var assembly = mClientType.Assembly;
                var requestType = assembly.GetType("Aliyun.OSS.ListObjectsRequest");
                var listingType = assembly.GetType("Aliyun.OSS.ObjectListing");
                var list = mClientType.GetMethod("ListObjects", new[] { requestType });
                if (list == null)
                {
                    Debug.LogError("[ResPack] OSS 组件里没有 ListObjects。");
                    return false;
                }
                var marker = string.Empty;
                for (var page = 0; page < 1000; page++)
                {
                    var request = Activator.CreateInstance(requestType, BucketName);
                    requestType.GetProperty("Prefix").SetValue(request, prefix);
                    requestType.GetProperty("MaxKeys").SetValue(request, 100);
                    if (!string.IsNullOrEmpty(marker))
                    {
                        requestType.GetProperty("Marker").SetValue(request, marker);
                    }

                    var listing = list.Invoke(mClient, new[] { request });
                    var summaries = (IEnumerable)listingType.GetProperty("ObjectSummaries").GetValue(listing);
                    string last = null;
                    foreach (var summary in summaries)
                    {
                        var key = (string)summary.GetType().GetProperty("Key").GetValue(summary);
                        keys.Add(key);
                        last = key;
                    }

                    if (!(bool)listingType.GetProperty("IsTruncated").GetValue(listing))
                    {
                        break;
                    }

                    marker = (string)listingType.GetProperty("NextMarker").GetValue(listing);
                    if (string.IsNullOrEmpty(marker))
                    {
                        marker = last;
                    }

                    if (string.IsNullOrEmpty(marker))
                    {
                        break;
                    }
                }
            }
            catch (Exception exception)
            {
                Debug.LogError("[ResPack] OSS 列举失败 " + prefix + "：" + Describe(exception));
                return false;
            }

            mListed.Add(prefix, keys);
            return true;
        }

        /// <summary>
        /// 上传对象，带内容 MD5。
        /// </summary>
        /// <param name="filePath">本地文件。</param>
        /// <param name="objectName">对象名。</param>
        /// <returns>成功时为 true。</returns>
        private bool Put(string filePath, string objectName)
        {
            try
            {
                var assembly = mClientType.Assembly;
                var metaType = assembly.GetType("Aliyun.OSS.ObjectMetadata");
                var meta = Activator.CreateInstance(metaType);
                using (var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, 1))
                {
                    string contentMd5;
                    using (var md5 = MD5.Create())
                    {
                        contentMd5 = Convert.ToBase64String(md5.ComputeHash(stream));
                    }

                    stream.Position = 0;
                    metaType.GetProperty("ContentMd5").SetValue(meta, contentMd5);
                    metaType.GetProperty("ContentType").SetValue(meta, "application/octet-stream");
                    var put = mClientType.GetMethod("PutObject", new[] { typeof(string), typeof(string), typeof(Stream), metaType });
                    if (put == null)
                    {
                        Debug.LogError("[ResPack] OSS 组件里没有 PutObject。");
                        return false;
                    }
                    var result = put.Invoke(mClient, new[] { BucketName, objectName, stream, meta });
                    var etag = result.GetType().GetProperty("ETag").GetValue(result);
                    Debug.Log("[ResPack] OSS Put " + objectName + " ETag " + etag);
                }

                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError("[ResPack] OSS 上传失败 " + objectName + "：" + Describe(exception));
                return false;
            }
        }

        /// <summary>
        /// 目录名只允许字母、数字、下划线和横线。
        /// </summary>
        /// <param name="name">目录名。</param>
        /// <returns>合法时为 true。</returns>
        private static bool ValidDir(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return false;
            }

            for (var i = 0; i < name.Length; i++)
            {
                var c = name[i];
                if (!char.IsLetterOrDigit(c) && c != '_' && c != '-')
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 加载 OSS 组件。自动引用是关的，所以从文件加载。
        /// </summary>
        /// <returns>组件。找不到时为空。</returns>
        private static Assembly LoadAssembly()
        {
            if (sAssembly != null)
            {
                return sAssembly;
            }

            var path = Path.GetFullPath(Path.Combine(Application.dataPath, "../" + DllRelative));
            if (!File.Exists(path))
            {
                Debug.LogError("[ResPack] 找不到 OSS 组件：" + path);
                return null;
            }

            sAssembly = Assembly.LoadFrom(path);
            return sAssembly;
        }

        /// <summary>
        /// 把 OSS 异常里的错误码和请求号带出来，不打印密钥。
        /// </summary>
        /// <param name="exception">异常。</param>
        /// <returns>给日志看的说明。</returns>
        private static string Describe(Exception exception)
        {
            var inner = exception is TargetInvocationException && exception.InnerException != null
                ? exception.InnerException
                : exception;
            var type = inner.GetType();
            if (type.FullName == "Aliyun.OSS.Common.OssException")
            {
                var code = type.GetProperty("ErrorCode")?.GetValue(inner);
                var requestId = type.GetProperty("RequestId")?.GetValue(inner);
                return code + " " + inner.Message + " RequestID " + requestId;
            }

            return inner.Message;
        }
    }
}
#endif
