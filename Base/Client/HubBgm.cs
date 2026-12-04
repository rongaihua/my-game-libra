//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-04
// Desc: 两个游戏各自的背景音乐：有选择用选择，没有就随机，记在本地
//---

using UnityEngine;

namespace MyGame
{
    /// <summary>
    /// 车运、蚁挑各记一首。没记过时每次进场景随机一首。
    /// </summary>
    public static class HubBgm
    {
        public enum Game
        {
            SeeWho = 0,
            TiaoZhan = 1,
        }

        public readonly struct Song
        {
            public readonly int Id;
            public readonly string Name;
            public readonly string ClipPath;
            public readonly string CoverPath;

            public Song(int id, string name, string clipPath, string coverPath)
            {
                Id = id;
                Name = name;
                ClipPath = clipPath;
                CoverPath = coverPath;
            }
        }

        public const string Duration = "02:30";

        private const string MusicRoot = ResMgr.PackageRoot + "Res/Hub/Music/music_";
        private const string CoverRoot = ResMgr.PackageRoot + "Res/Hub/Cover/music_";
        private const string SeeWhoKey = "hub_bgm_seewho";
        private const string TiaoZhanKey = "hub_bgm_tzxc";

        private static readonly Song[] sSongs =
        {
            new Song(1, "暖秋回廊", MusicRoot + "01.mp3", CoverRoot + "01.jpg"),
            new Song(2, "春日序曲", MusicRoot + "02.mp3", CoverRoot + "02.jpg"),
            new Song(3, "冬日遐想", MusicRoot + "03.mp3", CoverRoot + "03.jpg"),
            new Song(4, "晴日序章", MusicRoot + "04.mp3", CoverRoot + "04.jpg"),
            new Song(5, "柔光之境", MusicRoot + "05.mp3", CoverRoot + "05.jpg"),
            new Song(6, "田野慢调", MusicRoot + "06.mp3", CoverRoot + "06.jpg"),
            new Song(7, "乡间漫步", MusicRoot + "07.mp3", CoverRoot + "07.jpg"),
            new Song(8, "小桥流水", MusicRoot + "08.mp3", CoverRoot + "08.jpg"),
            new Song(9, "悠闲时光", MusicRoot + "09.mp3", CoverRoot + "09.jpg"),
            new Song(10, "夜街微光", MusicRoot + "10.mp3", CoverRoot + "10.jpg"),
            new Song(11, "原野轻语", MusicRoot + "11.mp3", CoverRoot + "11.jpg"),
            new Song(12, "小镇清晨", MusicRoot + "12.mp3", CoverRoot + "12.jpg"),
            new Song(13, "小镇午后", MusicRoot + "13.mp3", CoverRoot + "13.jpg"),
            new Song(14, "农场物语", MusicRoot + "14.mp3", CoverRoot + "14.jpg"),
        };

        private static readonly AudioClip[] sClips = new AudioClip[15];
        private static readonly Texture2D[] sCovers = new Texture2D[15];
        private static readonly ResHandle[] sClipHandles = new ResHandle[15];
        private static readonly ResHandle[] sCoverHandles = new ResHandle[15];
        private static ResMgr sLoadedBy;
        private static bool sPrefsReady;
        private static int sSeeWho;
        private static int sTiaoZhan;

        public static int Count => sSongs.Length;

        public static Song Get(int index)
        {
            return sSongs[index];
        }

        /// <summary>
        /// 这个游戏记下的曲目。没有返回 0。
        /// </summary>
        public static int Selected(Game game)
        {
            EnsurePrefs();
            return game == Game.SeeWho ? sSeeWho : sTiaoZhan;
        }

        /// <summary>
        /// 记下这一首，下次进这个游戏就播它。
        /// </summary>
        public static void Save(Game game, int id)
        {
            if (id < 1 || id > sSongs.Length)
            {
                return;
            }

            EnsurePrefs();
            if (game == Game.SeeWho)
            {
                sSeeWho = id;
                PlayerPrefs.SetInt(SeeWhoKey, id);
            }
            else
            {
                sTiaoZhan = id;
                PlayerPrefs.SetInt(TiaoZhanKey, id);
            }

            PlayerPrefs.Save();
        }

        /// <summary>
        /// 有选择用选择，没有就随机一首。每次调用没选过时都会重新随机。
        /// </summary>
        public static AudioClip Clip(Game game)
        {
            var id = Selected(game);
            if (id <= 0)
            {
                id = Random.Range(1, sSongs.Length + 1);
            }

            return Load(id);
        }

        /// <summary>
        /// 总入口自己没有曲目档，进来随机一首。
        /// </summary>
        public static AudioClip RandomClip()
        {
            return Load(Random.Range(1, sSongs.Length + 1));
        }

        public static AudioClip Load(int id)
        {
            if (id < 1 || id > sSongs.Length || !Bind())
            {
                return null;
            }

            if (sClips[id] != null)
            {
                return sClips[id];
            }

            var handle = G.ResMgr.Load(sSongs[id - 1].ClipPath);
            var clip = handle == null ? null : handle.Asset as AudioClip;
            if (clip == null)
            {
                G.ResMgr.Release(handle);
                return null;
            }

            sClipHandles[id] = handle;
            sClips[id] = clip;
            return clip;
        }

        public static Texture2D Cover(int id)
        {
            if (id < 1 || id > sSongs.Length || !Bind())
            {
                return null;
            }

            if (sCovers[id] != null)
            {
                return sCovers[id];
            }

            var handle = G.ResMgr.Load(sSongs[id - 1].CoverPath);
            var cover = handle == null ? null : handle.Asset as Texture2D;
            if (cover == null)
            {
                G.ResMgr.Release(handle);
                return null;
            }

            sCoverHandles[id] = handle;
            sCovers[id] = cover;
            return cover;
        }

        /// <summary>
        /// 曲目挂在当前这次资源管理器上。管理器换过（入口销毁后重建）就丢掉上一份句柄。
        /// </summary>
        private static bool Bind()
        {
            if (!G.IsReady && !G.Init())
            {
                return false;
            }

            if (G.ResMgr == null)
            {
                return false;
            }

            if (sLoadedBy != G.ResMgr)
            {
                DropLoaded();
                sLoadedBy = G.ResMgr;
            }

            return true;
        }

        /// <summary>
        /// 上一份资源管理器已经在销毁时卸掉缓存，这里只清引用。
        /// </summary>
        private static void DropLoaded()
        {
            for (var i = 0; i < sClips.Length; i++)
            {
                sClips[i] = null;
                sCovers[i] = null;
                if (sClipHandles[i] != null)
                {
                    sClipHandles[i] = null;
                }

                if (sCoverHandles[i] != null)
                {
                    sCoverHandles[i] = null;
                }
            }
        }

        private static void EnsurePrefs()
        {
            if (sPrefsReady)
            {
                return;
            }

            sPrefsReady = true;
            sSeeWho = Clamp(PlayerPrefs.GetInt(SeeWhoKey, 0));
            sTiaoZhan = Clamp(PlayerPrefs.GetInt(TiaoZhanKey, 0));
        }

        private static int Clamp(int id)
        {
            return id >= 1 && id <= sSongs.Length ? id : 0;
        }
    }
}
