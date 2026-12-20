using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using BeatSaberPlaylistsLib;
using BeatSaberPlaylistsLib.Types;
using UnityEngine;

/*
 * Yoinked from Playlists Lib with some changes
 * Original Author: Zingabopp
 */

namespace PlaylistManager.Types
{
    public class CoverImage : IDeferredSpriteLoad
    {
        public string Path { get; private set; }
        private Sprite _sprite;
        private bool SpriteLoadQueued;

        public bool SpriteWasLoaded { get; private set; }
        public bool Blacklist { get; private set; }
        public event EventHandler SpriteLoaded;

        private static bool CoroutineRunning = false;
        private static readonly Queue<CoverImage> SpriteQueue = new();

        public CoverImage(string path)
        {
            Path = path;
            SpriteWasLoaded = false;
            Blacklist = false;
            SpriteLoadQueued = false;
        }

        public Sprite Sprite
        {
            get
            {
                if (_sprite == null)
                {
                    if (!SpriteLoadQueued)
                    {
                        SpriteLoadQueued = true;
                        QueueLoadSprite(this);
                    }
                    return BeatSaberMarkupLanguage.Utilities.ImageResources.WhitePixel;
                }
                return _sprite;
            }
        }

        public static YieldInstruction LoadWait = new WaitForEndOfFrame();

        private static void QueueLoadSprite(CoverImage coverImage)
        {
            SpriteQueue.Enqueue(coverImage);
            if (!CoroutineRunning)
                SharedCoroutineStarter.instance.StartCoroutine(SpriteLoadCoroutine());
        }

        private static IEnumerator SpriteLoadCoroutine()
        {
            CoroutineRunning = true;
            while (SpriteQueue.Count > 0)
            {
                yield return LoadWait;
                var task = LoadSpriteAsync(SpriteQueue.Dequeue());
                yield return new WaitUntil(() => task.IsCompleted);
            }
            CoroutineRunning = false;
        }

        private static async Task LoadSpriteAsync(CoverImage coverImage)
        {
            try
            {
                var imageBytes = await File.ReadAllBytesAsync(coverImage.Path);
                coverImage._sprite = await BeatSaberMarkupLanguage.Utilities.LoadSpriteAsync(imageBytes);
                if (coverImage._sprite != null)
                {
                    coverImage.SpriteWasLoaded = true;
                }
                else
                {
                    Plugin.Log.Critical("Could not load " + coverImage.Path);
                    coverImage.SpriteWasLoaded = false;
                    coverImage.Blacklist = true;
                }
                coverImage.SpriteLoaded?.Invoke(coverImage, null);
            }
            catch (Exception e)
            {
                Plugin.Log.Critical("Could not load " + coverImage.Path + "\nException message: " + e.Message);
                coverImage.SpriteWasLoaded = false;
                coverImage.Blacklist = true;
                coverImage.SpriteLoaded?.Invoke(coverImage, null);
            }
        }
    }
}
