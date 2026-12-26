using System;
using HarmonyLib;
using ModLoader;
using SFS.Parts;
using SFS.World;
using UnityEngine;

namespace MyFirstSFSMod
{
    public class Main : Mod
    {
        public static Main Instance;

        public Main()
        {
            Instance = this;
        }

        public override string ModNameID => "HeatOcclusionMod";
        public override string DisplayName => "Heat Occlusion Mod Beta-v1.0.0";
        public override string Author => "Cyn Ab";
        public override string MinimumGameVersionNecessary => "1.5.10.2";
        public override string ModVersion => "1.0.0-Beta";
        public override string Description => "Simulates aerodynamic wake shielding to protect unattached payloads, probes, and astronauts inside cargo bays from atmospheric reentry heating. (Beta Release)";

        public override void Load()
        {
            Harmony harmony = new Harmony(ModNameID);
            harmony.PatchAll();
        }
    }

    [HarmonyPatch(typeof(GameManager), "Update")]
    public static class GameManagerHeatPatch
    {
        private static float GetRocketSpan(Rocket r)
        {
            float minX = float.MaxValue, maxX = float.MinValue;
            float minY = float.MaxValue, maxY = float.MinValue;
            foreach (Part p in r.partHolder.parts)
            {
                if (p == null) continue;
                Vector2 pos = p.transform.position;
                if (pos.x < minX) minX = pos.x;
                if (pos.x > maxX) maxX = pos.x;
                if (pos.y < minY) minY = pos.y;
                if (pos.y > maxY) maxY = pos.y;
            }
            return (maxX - minX) + (maxY - minY);
        }

        static void Postfix()
        {
            try
            {
                if (GameManager.main == null || GameManager.main.rockets == null) return;

                foreach (Rocket rocket in GameManager.main.rockets)
                {
                    if (rocket == null || rocket.partHolder == null || rocket.partHolder.parts.Count == 0) continue;

                    float mySpan = GetRocketSpan(rocket);
                    Vector2 center = rocket.partHolder.parts[rocket.partHolder.parts.Count / 2].transform.position;
                    bool isProtected = false;

                    foreach (Rocket other in GameManager.main.rockets)
                    {
                        if (other == null || other == rocket || other.partHolder == null || other.partHolder.parts.Count == 0) continue;

                        // الصندوق الكبير فقط هو من يحمي الرائد الصغير، أما الصندوق نفسه فيحترق طبيعياً
                        if (GetRocketSpan(other) > mySpan)
                        {
                            foreach (Part otherPart in other.partHolder.parts)
                            {
                                if (otherPart == null) continue;
                                if (((Vector2)otherPart.transform.position - center).sqrMagnitude < 2500f)
                                {
                                    isProtected = true;
                                    break;
                                }
                            }
                        }
                        if (isProtected) break;
                    }

                    if (isProtected)
                    {
                        foreach (Part p in rocket.partHolder.parts)
                        {
                            if (p != null)
                            {
                                p.temperature = float.NegativeInfinity;
                            }
                        }
                    }
                }
            }
            catch { }
        }
    }
}
