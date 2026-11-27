using System;
using System.Linq;
using UnityEngine;

namespace AirBridge.Mission
{
    [Serializable]
    internal sealed class RescueDispatch
    {
        public string id, title, cargo, opening, question, followup;
        public int quantity;
    }

    [Serializable]
    internal sealed class RescueRoute
    {
        public string id, title, opening, clue;
    }

    [Serializable]
    internal sealed class RescueHandover
    {
        public string id, title, interaction, opening, clue;
    }

    [Serializable]
    internal sealed class RescuePreset
    {
        public string title, dispatch, route, handover;
    }

    internal sealed class RescueCatalog
    {
        private const string ResourcePath = "RescueScenarios/";
        [Serializable] private sealed class Presets { public RescuePreset[] missions; }
        public readonly RescueDispatch[] Dispatches = Read<RescueDispatch>("Dispatch");
        public readonly RescueRoute[] Routes = Read<RescueRoute>("Flight");
        public readonly RescueHandover[] Handovers = Read<RescueHandover>("Handover");
        public readonly RescuePreset[] Missions = JsonUtility.FromJson<Presets>(
            Resources.Load<TextAsset>(ResourcePath + "Presets").text).missions;

        private static T[] Read<T>(string folder) => Resources.LoadAll<TextAsset>(ResourcePath + folder)
            .OrderBy(asset => asset.name, StringComparer.Ordinal).Select(asset => JsonUtility.FromJson<T>(asset.text)).ToArray();

        public static AudioClip Audio(string key) => Resources.Load<AudioClip>(ResourcePath + "Audio/" + key);
    }

    [Serializable]
    public sealed class RescueSupply
    {
        public string id, label;
        public GameObject shelfItem, carriedItem;
    }

    [Serializable]
    public sealed class RescueArrival
    {
        public string id;
        public GameObject root;
        public Transform destination, playerApproach, caller, receiver, dropOff;
        public Collider surface;
    }
}
