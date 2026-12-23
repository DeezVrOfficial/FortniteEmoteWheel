/*
 * ii's Stupid Menu  Libraries/Networking/Patreon.cs
 * A mod menu for Gorilla Tag with over 2000+ mods
 *
 * Copyright (C) 2026  Goldentrophy Software
 * https://tianjo.cc/goldentrophy/iis.Stupid.Menu
 *
 * This program is free software: you can redistribute it and/or modify
 * it under the terms of the GNU General Public License as published by
 * the Free Software Foundation, either version 3 of the License, or
 * (at your option) any later version.
 *
 * This program is distributed in the hope that it will be useful,
 * but WITHOUT ANY WARRANTY; without even the implied warranty of
 * MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
 * GNU General Public License for more details.
 *
 * You should have received a copy of the GNU General Public License
 * along with this program.  If not, see <https://www.gnu.org/licenses/>.
 */

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Rendering;

namespace FortniteEmoteWheel.Tools;

public class Patreon : MonoBehaviour
{
    public const byte PatreonByte = 74;

    public static Patreon instance;
    public static bool IndicatorsEnabled = true;

    public readonly List<PatreonMembership> PatreonMembers = new();

    private static readonly HashSet<string> HiddenIndicators = new();
    private static readonly Dictionary<string, Texture2D> Icons = new();
    private static readonly HashSet<string> IconsLoading = new();

    private readonly Dictionary<VRRig, GameObject> iconPool = new();
    private Material iconMaterial;

    public readonly struct PatreonMembership
    {
        public readonly string UserId;
        public readonly string TierName;
        public readonly string IconURL;
        public readonly Color Color;

        public PatreonMembership(string userId, string tierName, string iconURL, Color color)
        {
            UserId = userId;
            TierName = tierName;
            IconURL = iconURL;
            Color = color;
        }
    }

    private void Awake()
    {
        instance = this;
        PhotonNetwork.NetworkingClient.EventReceived += EventReceived;
    }

    private void OnDestroy()
    {
        PhotonNetwork.NetworkingClient.EventReceived -= EventReceived;
        if (instance == this)
            instance = null;
    }

    public static bool TryGetMembership(string userId, out PatreonMembership membership)
    {
        membership = default;
        if (instance == null || string.IsNullOrEmpty(userId))
            return false;

        membership = instance.PatreonMembers.FirstOrDefault(m => m.UserId == userId);
        return membership.UserId != null;
    }

    public static bool IsPlayerPatreonMember(NetPlayer player) => TryGetMembership(player?.UserId, out _);

    public static KeyValuePair<NetPlayer, PatreonMembership>[] GetAllMembersInRoom()
    {
        if (!PhotonNetwork.InRoom || instance == null)
            return Array.Empty<KeyValuePair<NetPlayer, PatreonMembership>>();

        return VRRigCache.ActiveRigs
            .Where(rig => rig != null && !rig.isLocal && rig.Creator != null)
            .Select(rig => (rig.Creator, found: TryGetMembership(rig.Creator.UserId, out PatreonMembership m), m))
            .Where(x => x.found)
            .Select(x => new KeyValuePair<NetPlayer, PatreonMembership>(x.Creator, x.m))
            .ToArray();
    }

    private void Update()
    {
        foreach (VRRig rig in iconPool.Keys.Where(ShouldRemove).ToList())
        {
            Destroy(iconPool[rig]);
            iconPool.Remove(rig);
        }

        if (!IndicatorsEnabled || !PhotonNetwork.InRoom)
            return;

        Transform camera = GorillaTagger.Instance?.mainCamera?.transform;
        if (camera == null)
            return;

        foreach (VRRig rig in VRRigCache.ActiveRigs)
        {
            if (rig == null || rig.isLocal || rig.Creator == null || HiddenIndicators.Contains(rig.Creator.UserId))
                continue;

            if (!TryGetMembership(rig.Creator.UserId, out PatreonMembership membership))
                continue;

            if (!iconPool.TryGetValue(rig, out GameObject indicator))
            {
                indicator = CreateIndicator(rig, membership);
                iconPool.Add(rig, indicator);
            }

            float distance = 1.25f;
            Vector3 anchor = rig.transform.position;
            Vector3 up = rig.transform.up;

            indicator.transform.localScale = new Vector3(0.4f, 0.4f, 0.01f) * rig.scaleFactor;
            indicator.transform.position = anchor + up * (distance * rig.scaleFactor);
            indicator.transform.LookAt(camera.position);

            Transform nameTag = indicator.transform.Find($"{Constants.Name}_PatreonTier");
            nameTag.position = anchor + up * ((distance + 0.25f) * rig.scaleFactor);
            nameTag.LookAt(camera.position);
            nameTag.Rotate(0f, 180f, 0f);

            Renderer renderer = indicator.GetComponent<Renderer>();
            if (renderer.material.mainTexture == null && Icons.TryGetValue(membership.IconURL ?? "", out Texture2D icon))
                renderer.material.mainTexture = icon;
        }
    }

    private bool ShouldRemove(VRRig rig) =>
        !IndicatorsEnabled ||
        rig == null ||
        !rig.gameObject.activeInHierarchy ||
        rig.Creator == null ||
        !IsPlayerPatreonMember(rig.Creator) ||
        HiddenIndicators.Contains(rig.Creator.UserId);

    private GameObject CreateIndicator(VRRig rig, PatreonMembership membership)
    {
        GameObject indicator = GameObject.CreatePrimitive(PrimitiveType.Cube);
        indicator.name = $"{Constants.Name}_PatreonIcon";
        Destroy(indicator.GetComponent<Collider>());

        if (iconMaterial == null)
        {
            iconMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("GorillaTag/UberShader"));
            iconMaterial.SetFloat("_Surface", 1);
            iconMaterial.SetFloat("_Blend", 0);
            iconMaterial.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            iconMaterial.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            iconMaterial.SetFloat("_ZWrite", 0);
            iconMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            iconMaterial.renderQueue = (int)RenderQueue.Transparent;
        }

        Renderer renderer = indicator.GetComponent<Renderer>();
        renderer.material = new Material(iconMaterial) { color = Color.white };
        if (Icons.TryGetValue(membership.IconURL ?? "", out Texture2D icon))
            renderer.material.mainTexture = icon;
        else
            StartCoroutine(LoadIcon(membership.IconURL));

        GameObject tier = new($"{Constants.Name}_PatreonTier");
        tier.transform.localScale = new Vector3(0.25f, 0.25f, 0.25f);
        TextMeshPro text = tier.AddComponent<TextMeshPro>();
        text.fontSize = 4.8f;
        text.alignment = TextAlignmentOptions.Center;
        text.text = membership.TierName;
        text.color = membership.Color;
        if (rig.playerText1 != null)
            text.font = rig.playerText1.font;
        text.transform.localScale = new Vector3(0.4f, 0.4f, 0.4f);
        text.transform.SetParent(indicator.transform, false);

        return indicator;
    }

    private static IEnumerator LoadIcon(string url)
    {
        if (string.IsNullOrEmpty(url) || Icons.ContainsKey(url) || !IconsLoading.Add(url))
            yield break;

        using UnityWebRequest request = UnityWebRequestTexture.GetTexture(url);
        yield return request.SendWebRequest();

        IconsLoading.Remove(url);
        if (request.result == UnityWebRequest.Result.Success)
            Icons[url] = DownloadHandlerTexture.GetContent(request);
    }

    private static void EventReceived(EventData data)
    {
        try
        {
            if (data.Code != PatreonByte || data.CustomData is not object[] args || args.Length < 2)
                return;

            Player sender = PhotonNetwork.CurrentRoom?.GetPlayer(data.Sender);
            if (sender == null || string.IsNullOrEmpty(sender.UserId) || !TryGetMembership(sender.UserId, out _))
                return;

            if (args[0] as string != "indicator" || args[1] is not bool shown)
                return;

            if (shown)
                HiddenIndicators.Remove(sender.UserId);
            else
                HiddenIndicators.Add(sender.UserId);
        }
        catch
        {
        }
    }
}
