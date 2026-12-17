using System;
using System.Collections.Generic;
using UnityEngine;

namespace HauntedMansion.Audio
{
    [Serializable]
    public struct SoundEntry
    {
        public SoundId id;
        public AudioClip clip;
        [Range(0f, 1.5f)] public float baseVolume;
        [Range(0.5f, 1.5f)] public float pitchMin;
        [Range(0.5f, 1.5f)] public float pitchMax;
        [Range(0f, 2f)] public float minCooldownSeconds;
        public bool loop;
    }

    [CreateAssetMenu(fileName = "SoundLibrary", menuName = "Haunted Mansion/Sound Library")]
    public class SoundLibrarySO : ScriptableObject
    {
        public const string DefaultResourcesPath = "Audio/SoundLibrary";

        [SerializeField] private List<SoundEntry> entries = new List<SoundEntry>();

        private Dictionary<SoundId, SoundEntry> lookup;

        public IReadOnlyList<SoundEntry> Entries => entries;

        private void OnEnable()
        {
            RebuildLookup();
        }

        public void RebuildLookup()
        {
            if (lookup == null)
            {
                lookup = new Dictionary<SoundId, SoundEntry>();
            }
            else
            {
                lookup.Clear();
            }

            if (entries == null)
                return;

            for (int i = 0; i < entries.Count; i++)
            {
                SoundEntry entry = entries[i];
                if (entry.id != SoundId.None)
                {
                    lookup[entry.id] = entry;
                }
            }
        }

        public bool TryGetEntry(SoundId id, out SoundEntry entry)
        {
            if (lookup == null)
            {
                RebuildLookup();
            }

            if (id == SoundId.None || lookup == null)
            {
                entry = default;
                return false;
            }

            return lookup.TryGetValue(id, out entry);
        }

        public void SetOrUpdateEntry(SoundEntry entry)
        {
            if (entry.id == SoundId.None)
                return;

            if (entries == null)
            {
                entries = new List<SoundEntry>();
            }

            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].id == entry.id)
                {
                    entries[i] = entry;
                    RebuildLookup();
                    return;
                }
            }

            entries.Add(entry);
            RebuildLookup();
        }
    }
}
