//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-04
// Desc: 资源包远端上传和下载。地址为空时不发请求
//---

using System;
using System.IO;
using System.Net;

namespace MyGame
{
    /// <summary>
    /// 远端收发。上传给打包脚本用，下载给真机在缓存缺失时用。地址空着就记一笔并返回。
    /// </summary>
    public static class ResPackRemote
    {
        /// <summary>
        /// 把一个包文件 PUT 到地址。地址为空时不上传。
        /// </summary>
        /// <param name="filePath">本地文件。</param>
        /// <param name="url">完整地址。</param>
        /// <returns>上传成功，或地址为空因而跳过时为 true。</returns>
        public static bool Upload(string filePath, string url)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            {
                Logger.Error("[ResPack] 要上传的文件不存在：" + filePath);
                return false;
            }

            if (string.IsNullOrWhiteSpace(url))
            {
                Logger.Warn("[ResPack] 上传地址为空，跳过上传：" + filePath);
                return true;
            }

            try
            {
                var request = (HttpWebRequest)WebRequest.Create(url);
                request.Method = "PUT";
                request.Timeout = 120000;
                request.ContentType = "application/octet-stream";
                request.ContentLength = new FileInfo(filePath).Length;
                using (var source = File.OpenRead(filePath))
                using (var target = request.GetRequestStream())
                {
                    source.CopyTo(target);
                }

                using (var response = (HttpWebResponse)request.GetResponse())
                {
                    var code = (int)response.StatusCode;
                    if (code >= 200 && code < 300)
                    {
                        Logger.Info("[ResPack] 已上传 " + filePath + " -> " + url);
                        return true;
                    }

                    Logger.Error("[ResPack] 上传失败 " + url + "，状态 " + code);
                    return false;
                }
            }
            catch (Exception exception)
            {
                Logger.Error("[ResPack] 上传失败 " + url + "：" + exception.Message);
                return false;
            }
        }

        /// <summary>
        /// 把远端包下载到本地。地址为空不发请求。文件已在且 MD5 一致时也不发请求。
        /// </summary>
        /// <param name="url">完整地址。</param>
        /// <param name="destPath">保存路径。</param>
        /// <param name="md5">期望的 MD5。为空时不校验。</param>
        /// <returns>文件已经在本地，或这次下载成功时为 true。</returns>
        public static bool Download(string url, string destPath, string md5)
        {
            if (!string.IsNullOrEmpty(destPath) && File.Exists(destPath))
            {
                if (string.IsNullOrEmpty(md5) || string.Equals(ResPackHash.FileMd5(destPath), md5, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                File.Delete(destPath);
            }

            if (string.IsNullOrWhiteSpace(url))
            {
                Logger.Warn("[ResPack] 远端地址为空，跳过下载。");
                return false;
            }

            var tempPath = destPath + ".tmp";
            try
            {
                var directory = Path.GetDirectoryName(destPath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var request = (HttpWebRequest)WebRequest.Create(url);
                request.Method = "GET";
                request.Timeout = 120000;
                using (var response = (HttpWebResponse)request.GetResponse())
                using (var source = response.GetResponseStream())
                using (var target = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    if (source == null)
                    {
                        Logger.Error("[ResPack] 下载没有内容：" + url);
                        return false;
                    }

                    source.CopyTo(target);
                }

                if (File.Exists(destPath))
                {
                    File.Delete(destPath);
                }

                File.Move(tempPath, destPath);
                if (!string.IsNullOrEmpty(md5) && !string.Equals(ResPackHash.FileMd5(destPath), md5, StringComparison.OrdinalIgnoreCase))
                {
                    File.Delete(destPath);
                    Logger.Error("[ResPack] 下载内容和清单 MD5 不一致：" + url);
                    return false;
                }

                Logger.Info("[ResPack] 已下载 " + url);
                return true;
            }
            catch (Exception exception)
            {
                Logger.Error("[ResPack] 下载失败 " + url + "：" + exception.Message);
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }

                return false;
            }
        }
    }
}
