using BepInEx;
using GorillaNetworking;
using HarmonyLib;
using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using Valve.VR;

namespace FortniteEmoteWheel.Classes
{
    public class Wheel : MonoBehaviour
    {
        public static Wheel instance;

        private bool IsSteam;
        private GameObject Base;
        private GameObject Selector;

        private void Awake()
        {
            if (instance != null)
            {
                Destroy(this);
                return;
            }

            IsSteam = Traverse.Create(PlayFabAuthenticator.instance).Field("platform").GetValue().ToString().ToLower() == "steam";

            instance = this;
            Base = transform.Find("Base").gameObject;
            Selector = Base.transform.Find("Selected").gameObject;

            SetVisible(false);
        }

        public void SetVisible(bool visible) =>
            Base.SetActive(visible);

        public float GetTurnAngle(Vector2 position)
        {
            if (position.magnitude < 0.01f)
                return 90;

            float angle = Mathf.Atan2(position.y, position.x) * Mathf.Rad2Deg;

            return angle;
        }

        public Vector2 GetLeftJoystickAxis()
        {
            if (IsSteam)
                return SteamVR_Actions.gorillaTag_LeftJoystick2DAxis.GetAxis(SteamVR_Input_Sources.LeftHand);
            else
            {
                ControllerInputPoller.instance.leftControllerDevice.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis, out Vector2 leftJoystick);
                return leftJoystick;
            }
        }

        public Vector2 GetRightJoystickAxis()
        {
            if (IsSteam)
                return SteamVR_Actions.gorillaTag_RightJoystick2DAxis.GetAxis(SteamVR_Input_Sources.RightHand);
            else
            {
                ControllerInputPoller.instance.rightControllerDevice.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis, out Vector2 rightJoystick);
                return rightJoystick;
            }
        }

        public bool GetLeftJoystickDown()
        {
            if (IsSteam)
                return SteamVR_Actions.gorillaTag_LeftJoystickClick.GetState(SteamVR_Input_Sources.LeftHand);
            else
            {
                ControllerInputPoller.instance.leftControllerDevice.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxisClick, out bool leftJoystickClick);
                return leftJoystickClick;
            }
        }

        public bool GetRightJoystickDown()
        {
            if (IsSteam)
                return SteamVR_Actions.gorillaTag_RightJoystickClick.GetState(SteamVR_Input_Sources.RightHand);
            else
            {
                ControllerInputPoller.instance.rightControllerDevice.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxisClick, out bool rightJoystickClick);
                return rightJoystickClick;
            }
        }

        private float changePageDelay = 0f;
        private float prevRotation = -9999f;

        private int Selection = 0;
        private int Page = 0;

        public void Update()
        {
            bool bHeld = !XRSettings.isDeviceActive && UnityInput.Current.GetKey(KeyCode.B);
            bool vHeld = !XRSettings.isDeviceActive && UnityInput.Current.GetKey(KeyCode.V);
            bool leftButton = !XRSettings.isDeviceActive && Mouse.current.leftButton.isPressed;
            bool rightButton = !XRSettings.isDeviceActive && Mouse.current.rightButton.isPressed;

            Vector2 Direction = bHeld ? -new Vector2(Screen.width / 2f - Mouse.current.position.x.value, Screen.height / 2f - Mouse.current.position.y.value).normalized : GetRightJoystickAxis();

            if (GetLeftJoystickDown() || vHeld)
            {
                Plugin.emoteTime = -9999f;
                Plugin.audiomgr?.GetComponent<AudioSource>().Stop();
            }

            if ((leftButton || rightButton || Mathf.Abs(GetLeftJoystickAxis().x) > 0.5f) && Time.time > changePageDelay && Base.activeSelf)
            {
                changePageDelay = Time.time + 0.15f;
                int lastPage = NewEmotes.LastPage;

                Plugin.Play2DAudio(Plugin.LoadSoundFromResource("nav"), 0.5f);

                Page += (GetLeftJoystickAxis().x > 0.5f || rightButton ? 1 : -1);
                if (Page < 0)
                    Page = lastPage;

                if (Page > lastPage)
                    Page = 0;

                GameObject Pages = Base.transform.Find("Pages").gameObject;
                for (int i = 0; i < Pages.transform.childCount; i++)
                    Pages.transform.GetChild(i).gameObject.SetActive(int.Parse(Pages.transform.GetChild(i).name) == Page);
            }

            if (GetRightJoystickDown() || bHeld)
            {
                if (Time.time > Plugin.emoteTime)
                {
                    GameObject.Find("Player Objects/Player VR Controller/GorillaPlayer").GetComponent<GorillaSnapTurn>().enabled = false;
                    SetVisible(true);
                }

                if (Base.activeSelf)
                {
                    if (bHeld)
                    {
                        Base.transform.position = GorillaTagger.Instance.headCollider.transform.position + GorillaTagger.Instance.headCollider.transform.forward;
                        Base.transform.rotation = GorillaTagger.Instance.headCollider.transform.rotation * Quaternion.Euler(0f, 0f, 180f);
                    }

                    Selector.transform.localRotation = Quaternion.Euler(0f, 0f, 45 * Mathf.Round((GetTurnAngle(Direction) - 90f) / 45f));

                    if (Selector.transform.localRotation.z != prevRotation)
                        Plugin.Play2DAudio(Plugin.LoadSoundFromResource("nav"), 0.5f);
                    prevRotation = Selector.transform.localRotation.z;

                    int selected = (int)Math.Floor(Math.Round((GetTurnAngle(Direction) - 90f) / 45f));
                    Selection = selected;

                    string pageTitle = "";
                    string emoteTitle = "";

                    if (Page == 0)
                    {
                        pageTitle = "Deez's Emotes 1";
                        switch (selected)
                        {
                            case 0:
                                emoteTitle = "DANCE MOVES";
                                break;
                            case -1:
                                emoteTitle = "TAKE THE L";
                                break;
                            case -2:
                                emoteTitle = "REANIMATED";
                                break;
                            case -3:
                                emoteTitle = "ELECTRO SHUFFLE";
                                break;
                            case -4:
                                emoteTitle = "ORANGE JUSTICE";
                                break;
                            case -5:
                                emoteTitle = "RIDE THE PONY";
                                break;
                            case -6:
                            case 2:
                                emoteTitle = "FRESH";
                                break;
                            case 1:
                                emoteTitle = "ELECTRO SWING";
                                break;
                        }
                    }
                    if (Page == 1)
                    {
                        pageTitle = "Deez's Emotes 2";
                        switch (selected)
                        {
                            case 0:
                                emoteTitle = "FLOSS";
                                break;
                            case -1:
                                emoteTitle = "DISCO FEVER";
                                break;
                            case -2:
                                emoteTitle = "BOOGIE DOWN";
                                break;
                            case -3:
                                emoteTitle = "THE ROBOT";
                                break;
                            case -4:
                                emoteTitle = "BEST MATES";
                                break;
                        }
                    }
                    if (Page == 2)
                    {
                        pageTitle = "NEW";
                        switch (selected)
                        {
                            case 0:
                                emoteTitle = "PAWS & CLAWS";
                                break;
                            case -1:
                                emoteTitle = "GET GRIDDY";
                                break;
                            case -2:
                                emoteTitle = "PULL UP";
                                break;
                            case -3:
                                emoteTitle = "POPULAR VIBE";
                                break;
                            case -4:
                                emoteTitle = "LUCID DREAMS";
                                break;
                            case -5:
                                emoteTitle = "EMPTY OUT YOUR POCKETS";
                                break;
                            case -6:
                            case 2:
                                emoteTitle = "WHAT YOU WANT";
                                break;
                            case 1:
                                emoteTitle = "THE RENEGADE";
                                break;
                        }
                    }
                    if (Page == 3)
                    {
                        pageTitle = "COMMISSIONS 1";
                        switch (selected)
                        {
                            case 0:
                                emoteTitle = "JABBA SWITCHWAY";
                                break;
                            case -1:
                                emoteTitle = "INFINITE DAB";
                                break;
                            case -2:
                                emoteTitle = "CELEBRATE ME";
                                break;
                            case -3:
                                emoteTitle = "BILLY BOUNCE";
                                break;
                            case -4:
                                emoteTitle = "WINDMILL FLOSS";
                                break;
                            case -5:
                                emoteTitle = "HYPE";
                                break;
                            case -6:
                            case 2:
                                emoteTitle = "ENTRANCED";
                                break;
                            case 1:
                                emoteTitle = "LAUGH IT UP";
                                break;
                        }
                    }
                    if (Page == 4)
                    {
                        pageTitle = "COMMISSIONS 2";
                        switch (selected)
                        {
                            case 0:
                                emoteTitle = "SNOOP WALK";
                                break;
                            case -1:
                                emoteTitle = "SCENARIO";
                                break;
                            case -2:
                                emoteTitle = "NIGHT OUT";
                                break;
                            case -3:
                                emoteTitle = "POINT AND STRUT";
                                break;
                            case -4:
                                emoteTitle = "MOONGAZER";
                                break;
                            case -5:
                                emoteTitle = "ROLLIE";
                                break;
                            case -6:
                            case 2:
                                emoteTitle = "HEEL CLICK BREAKDOWN";
                                break;
                            case 1:
                                emoteTitle = "SWITCHSTEP";
                                break;
                        }
                    }
                    if (Page == 5)
                    {
                        pageTitle = "COMMISSIONS 3";
                        switch (selected)
                        {
                            case 0:
                                emoteTitle = "FREESTYLIN'";
                                break;
                            case -1:
                                emoteTitle = "GO MUFASA";
                                break;
                            case -2:
                                emoteTitle = "JUBI SLIDE";
                                break;
                            case -3:
                                emoteTitle = "RUNNING MAN";
                                break;
                            case -4:
                                emoteTitle = "ZANY";
                                break;
                            case -5:
                                emoteTitle = "PUMPERNICKEL";
                                break;
                            case -6:
                            case 2:
                                emoteTitle = "PONY UP";
                                break;
                            case 1:
                                emoteTitle = "HULA";
                                break;
                        }
                    }
                    if (Page == 6)
                    {
                        pageTitle = "COMMISSIONS 4";
                        switch (selected)
                        {
                            case 0:
                                emoteTitle = "NEVER GONNA'";
                                break;
                            case -1:
                                emoteTitle = "SAY SO";
                                break;
                            case -2:
                                emoteTitle = "TAKE IT SLOW";
                                break;
                            case -3:
                                emoteTitle = "MACARENA";
                                break;
                            case -4:
                                emoteTitle = "CUPID'S ARROW";
                                break;
                            case -5:
                                emoteTitle = "GANGNAM STYLE";
                                break;
                            case -6:
                            case 2:
                                emoteTitle = "REAL SLIM SHADY";
                                break;
                            case 1:
                                emoteTitle = "PARTY HIPS";
                                break;
                        }
                    }
                    if (Page == 7)
                    {
                        pageTitle = "COMMISSIONS 5";
                        switch (selected)
                        {
                            case 0:
                                emoteTitle = "OUT WEST";
                                break;
                            case -1:
                                emoteTitle = "MY WORLD";
                                break;
                            case -2:
                                emoteTitle = "JAKE BUG DANCE";
                                break;
                            case -3:
                                emoteTitle = "MIKU MIKU BEAM";
                                break;
                        }
                    }
                    if (Page >= NewEmotes.FirstPage)
                    {
                        pageTitle = NewEmotes.PageTitle(Page);
                        emoteTitle = NewEmotes.Get(Page, selected)?.Title ?? "";
                    }
                    Base.transform.Find("Canvas/PageName").GetComponent<Text>().text = pageTitle;
                    Base.transform.Find("Canvas/EmoteName").GetComponent<Text>().text = emoteTitle;
                }
            }
            else
            {
                if (Base.activeSelf)
                {
                    GameObject.Find("Player Objects/Player VR Controller/GorillaPlayer").GetComponent<GorillaSnapTurn>().enabled = true;
                    SetVisible(false);

                    if (Page == 0)
                    {
                        switch (Selection)
                        {
                            case 0:
                                Plugin.Emote("Dance Moves", "default");
                                break;
                            case -1:
                                VRRig.LocalRig.rightMiddle.calcT = 1f;
                                VRRig.LocalRig.rightMiddle.LerpFinger(1f, false);
                                Plugin.Emote("TakeTheL", "takethel", -1f, true);
                                break;
                            case -2:
                                Plugin.Emote("Reanimated", "reanimated", -1f, true);
                                break;
                            case -3:
                                Plugin.Emote("ElectroShuffle", "electroshuffle", -1f, true);
                                break;
                            case -4:
                                Plugin.Emote("OrangeJustice", "oj", -1f, true);
                                break;
                            case -5:
                                Plugin.Emote("RideThePony", "ridethepony", -1f, true);
                                break;
                            case -6:
                            case 2:
                                Plugin.Emote("Emote_Fresh", "fresh", -1f, true);
                                break;
                            case 1:
                                Plugin.Emote("ElectroSwing", "swing", -1f, true);
                                break;
                        }
                    }
                    if (Page == 1)
                    {
                        switch (Selection)
                        {
                            case 0:
                                VRRig.LocalRig.leftIndex.calcT = 1f;
                                VRRig.LocalRig.leftMiddle.calcT = 1f;

                                VRRig.LocalRig.rightIndex.calcT = 1f;
                                VRRig.LocalRig.rightMiddle.calcT = 1f;

                                VRRig.LocalRig.rightIndex.LerpFinger(1f, false);
                                VRRig.LocalRig.rightMiddle.LerpFinger(1f, false);

                                VRRig.LocalRig.leftIndex.LerpFinger(1f, false);
                                VRRig.LocalRig.leftMiddle.LerpFinger(1f, false);

                                Plugin.Emote("Emote_FlossDance_CMM", "floss", -1f, true);
                                break;
                            case -1:
                                VRRig.LocalRig.leftMiddle.calcT = 1f;
                                VRRig.LocalRig.rightMiddle.calcT = 1f;

                                VRRig.LocalRig.rightMiddle.LerpFinger(1f, false);
                                VRRig.LocalRig.leftMiddle.LerpFinger(1f, false);

                                Plugin.Emote("DiscoFever", "discofever", -1f, true);
                                break;
                            case -2:
                                VRRig.LocalRig.leftIndex.calcT = 1f;
                                VRRig.LocalRig.leftMiddle.calcT = 1f;

                                VRRig.LocalRig.rightIndex.calcT = 1f;
                                VRRig.LocalRig.rightMiddle.calcT = 1f;

                                VRRig.LocalRig.rightIndex.LerpFinger(1f, false);
                                VRRig.LocalRig.rightMiddle.LerpFinger(1f, false);

                                VRRig.LocalRig.leftIndex.LerpFinger(1f, false);
                                VRRig.LocalRig.leftMiddle.LerpFinger(1f, false);

                                Plugin.Emote("BoogieDownLoop", "boogiedown", -1f, true);
                                break;
                            case -3:
                                Plugin.Emote("Emote_RobotDance", "therobot", -1f, true);
                                break;
                            case -4:
                                VRRig.LocalRig.leftIndex.calcT = 1f;
                                VRRig.LocalRig.leftMiddle.calcT = 1f;

                                VRRig.LocalRig.rightIndex.calcT = 1f;
                                VRRig.LocalRig.rightMiddle.calcT = 1f;

                                VRRig.LocalRig.rightIndex.LerpFinger(1f, false);
                                VRRig.LocalRig.rightMiddle.LerpFinger(1f, false);

                                VRRig.LocalRig.leftIndex.LerpFinger(1f, false);
                                VRRig.LocalRig.leftMiddle.LerpFinger(1f, false);

                                Plugin.Emote("BestMates", "bestmates", -1f, true);
                                break;
                        }
                    }
                    if (Page == 2)
                    {
                        switch (Selection)
                        {
                            case 0:
                                Plugin.Emote("Paws&Claws", "pawsclaws", -1f, true);
                                break;
                            case -1:
                                Plugin.Emote("Get Griddy", "Emote_Griddles_Music_Loop_01", -1f, true);
                                break;
                            case -2:
                                Plugin.Emote("Pull Up", "Gas_Station_Loop", -1f, true);
                                break;
                            case -3:
                                Plugin.Emote("Popular Vibe", "Emote_SpeedDial_Loop", -1f, true);
                                break;
                            case -4:
                                Plugin.Emote("Lucid DreamsLoop", "Emote_KelpLinen_Music_Loop", -1f, true);
                                break;
                            case -5:
                                Plugin.Emote("Empty Out Your PocketsLoop", "eoyp", -1f, true);
                                break;
                            case -6:
                            case 2:
                                Plugin.Emote("WhatYouWant", "whatyouwant", -1f, true);
                                break;
                            case 1:
                                Plugin.Emote("The Renegade", "Emote_Just_Home_Music_Loop", -1f, true);
                                break;
                        }
                    }
                    if (Page == 3)
                    {
                        switch (Selection)
                        {
                            case 0:
                                Plugin.Emote("Jabba Switchway Loop", "Emote_January_Bop_Loop", -1f, true);
                                break;
                            case -1:
                                Plugin.Emote("InfinidabLoop", "infinitedab", -1f, true);
                                break;
                            case -2:
                                Plugin.Emote("Celebrate Me", "IP_Emote_Cottontail_Loop", -1f, true);
                                break;
                            case -3:
                                Plugin.Emote("BillyBounce", "billybounce", -1f, true);
                                break;
                            case -4:
                                Plugin.Emote("WindmillFloss", "whirlfloss", -1f, true);
                                break;
                            case -5:
                                Plugin.Emote("Hype", "hype", -1f, true);
                                break;
                            case -6:
                            case 2:
                                Plugin.Emote("Entranced", "entranced", -1f, true);
                                break;
                            case 1:
                                Plugin.Emote("LaughItUp", "Emote_Laugh_01");
                                break;
                        }
                    }
                    if (Page == 4)
                    {
                        switch (Selection)
                        {
                            case 0:
                                Plugin.Emote("SnoopWalk", "snoopwalk", -1f, true);
                                break;
                            case -1:
                                Plugin.Emote("Scenario", "scenario", -1f, true);
                                break;
                            case -2:
                                Plugin.Emote("Night Out", "nightout", -1f, true);
                                break;
                            case -3:
                                Plugin.Emote("pointandstrut", "pointandstrut", -1f, true);
                                break;
                            case -4:
                                Plugin.Emote("moongazer", "moongazer", -1f, true);
                                break;
                            case -5:
                                Plugin.Emote("Rollie", "Emote_Twist_Daytona_Music_Loop_01", -1f, true);
                                break;
                            case -6:
                            case 2:
                                Plugin.Emote("HEEL", "heelclickbreakdown", -1f, true);
                                break;
                            case 1:
                                Plugin.Emote("SwitchStep", "switchstep", -1f, true);
                                break;
                        }
                    }
                    if (Page == 5)
                    {
                        switch (Selection)
                        {
                            case 0:
                                Plugin.Emote("Freestylin'", "freestylin", -1f, true);
                                break;
                            case -1:
                                Plugin.Emote("Go Mufasa", "Emote_Sandwich_Bop_Loop", -1f, true);
                                break;
                            case -2:
                                Plugin.Emote("jubislide", "Emote_GoodbyeUpbeat_Loop", -1f, true);
                                break;
                            case -3:
                                Plugin.Emote("RunningMan", "Athena_Emote_Music_RunningMan", -1f, true);
                                break;
                            case -4:
                                Plugin.Emote("Zany", "zany", -1f, true);
                                break;
                            case -5:
                                Plugin.Emote("pumpernickel2", "Athena_Emotes_Music_PumpDance", -1f, true);
                                break;
                            case -6:
                            case 2:
                                Plugin.Emote("RideThePony", "ponyup", -1f, true);
                                break;
                            case 1:
                                Plugin.Emote("HULA", "emote_hula_01", -1f, true);
                                break;
                        }
                    }
                    if (Page == 6)
                    {
                        switch (Selection)
                        {
                            case 0:
                                VRRig.LocalRig.leftIndex.calcT = 1f;
                                VRRig.LocalRig.leftMiddle.calcT = 1f;

                                VRRig.LocalRig.rightIndex.calcT = 1f;
                                VRRig.LocalRig.rightMiddle.calcT = 1f;

                                VRRig.LocalRig.rightIndex.LerpFinger(1f, false);
                                VRRig.LocalRig.rightMiddle.LerpFinger(1f, false);

                                VRRig.LocalRig.leftIndex.LerpFinger(1f, false);
                                VRRig.LocalRig.leftMiddle.LerpFinger(1f, false);

                                Plugin.Emote("Never Gonna Loop", "Emote_NeverGonna_Loop_01", -1f, true);
                                break;
                            case -1:
                                Plugin.Emote("Say So", "Emote_HotPink_Loop_258", -1f, true);
                                break;
                            case -2:
                                Plugin.Emote("Takeitslow", "takeitslow", -1f, true);
                                break;
                            case -3:
                                Plugin.Emote("Macarena", "Emote_Macaroon_Music_Loop_01", -1f, true);
                                break;
                            case -4:
                                Plugin.Emote("cupid", "cupid", -1f, true);
                                break;
                            case -5:
                                Plugin.Emote("gangnam", "gangnam", -1f, true);
                                break;
                            case -6:
                            case 2:
                                Plugin.Emote("realslimshady", "slim", -1f, true);
                                break;
                            case 1:
                                Plugin.Emote("partyhips", "partyhips", -1f, true);
                                break;
                        }
                    }
                    if (Page == 7)
                    {
                        switch (Selection)
                        {
                            case 0:
                                Plugin.Emote("outwest", "outwest", -1f, true);
                                break;
                            case -1:
                                Plugin.Emote("myworld", "Myworld", -1f, true);
                                break;
                            case -2:
                                Plugin.Emote("Jake", "jake", -1f, true);
                                break;
                            case -3:
                                Plugin.Emote("miku", "miku", -1f, true);
                                break;
                        }
                    }
                    if (Page >= NewEmotes.FirstPage)
                    {
                        NewEmotes.Entry newEmote = NewEmotes.Get(Page, Selection);
                        if (newEmote != null)
                            Plugin.Emote(newEmote);
                    }
                    prevRotation = -9999f;
                }
            }
        }
    }

    public static class NewEmotes
    {
        public class Entry
        {
            public readonly string Id;
            public readonly string Title;
            public readonly bool HasIntro;

            public Entry(string id, string title, bool hasIntro = false)
            {
                Id = id;
                Title = title;
                HasIntro = hasIntro;
            }
        }

        public const int FirstPage = 8;
        private const int SlotsPerPage = 8;

        public static int LastPage => FirstPage + (All.Length - 1) / SlotsPerPage;

        public static string PageTitle(int page) => "NEW EMOTES " + (page - FirstPage + 1);

        public static Entry Get(int page, int selection)
        {
            if (page < FirstPage)
                return null;

            int slot = (SlotsPerPage - selection) % SlotsPerPage;
            int index = (page - FirstPage) * SlotsPerPage + slot;
            return index < All.Length ? All[index] : null;
        }

        public static readonly Entry[] All =
        {
            new Entry("7rings", "7 RINGS"),
            new Entry("advancedmath", "ADVANCED MATH"),
            new Entry("alliwantisyou", "ALL I WANT IS YOU"),
            new Entry("ankha", "ANKHA"),
            new Entry("backon74", "BACK ON 74"),
            new Entry("backstroke", "BACKSTROKE"),
            new Entry("beepbeepimasheep", "BEEP BEEP I'M A SHEEP"),
            new Entry("bicho", "BICHO"),

            new Entry("bimbamboom", "BIM BAM BOOM"),
            new Entry("blindinglights", "BLINDING LIGHTS"),
            new Entry("boneless", "BONELESS"),
            new Entry("boogiebomb", "BOOGIE BOMB"),
            new Entry("bouncewitit", "BOUNCE WIT' IT"),
            new Entry("boysaliar", "BOY'S A LIAR"),
            new Entry("breakdown", "BREAKDOWN"),
            new Entry("breakin", "BREAKIN'"),

            new Entry("breakneck", "BREAKNECK"),
            new Entry("bringitaround", "BRING IT AROUND"),
            new Entry("brooklynbloodpop", "BROOKLYN BLOOD POP"),
            new Entry("byebyebye", "BYE BYE BYE", true),
            new Entry("caffeinated", "CAFFEINATED"),
            new Entry("californiagurls", "CALIFORNIA GURLS"),
            new Entry("carshearer", "CAR SHEARER"),
            new Entry("caramelldansen", "CARAMELLDANSEN"),

            new Entry("carefree", "CAREFREE"),
            new Entry("catdance", "CAT DANCE"),
            new Entry("chickenwing", "CHICKEN WING IT"),
            new Entry("cleangroove", "CLEAN GROOVE"),
            new Entry("crabrave", "CRAB RAVE"),
            new Entry("crabby", "CRABBY"),
            new Entry("crackdown", "CRACKDOWN"),
            new Entry("crazyboy", "CRAZY BOY"),

            new Entry("cryforme", "CRY FOR ME"),
            new Entry("dancemonkey", "DANCE MONKEY"),
            new Entry("dancetherapy", "DANCE THERAPY"),
            new Entry("dancindomino", "DANCIN' DOMINO"),
            new Entry("daydream", "DAYDREAM"),
            new Entry("deepend", "DEEP END"),
            new Entry("dirtylaundry", "DIRTY LAUNDRY"),
            new Entry("discspinner", "DISC SPINNER"),

            new Entry("distraction", "DISTRACTION"),
            new Entry("dontstartnow", "DON'T START NOW"),
            new Entry("egotistic", "EGOTISTIC"),
            new Entry("elmosquito", "EL MOSQUITO"),
            new Entry("electroswingremix", "ELECTRO SWING REMIX"),
            new Entry("epstein", "EPSTEIN DANCE"),
            new Entry("evilplan", "EVIL PLAN"),
            new Entry("fandangle", "FANDANGLE"),

            new Entry("feelit", "FEEL IT", true),
            new Entry("feellikegod", "FEEL LIKE GOD"),
            new Entry("fiestafactory", "FIESTA FACTORY"),
            new Entry("fishin", "FISHIN'"),
            new Entry("flapper", "FLAPPER"),
            new Entry("flytotokyo", "FLY TO TOKYO"),
            new Entry("freeflow", "FREE FLOW", true),
            new Entry("freedomwheels", "FREEDOM WHEELS"),

            new Entry("freewheelin", "FREEWHEELIN'"),
            new Entry("gentleman", "GENTLEMAN"),
            new Entry("getdown", "GET DOWN"),
            new Entry("getfunky", "GET FUNKY"),
            new Entry("glyphic", "GLYPHIC"),
            new Entry("goatsimulator", "GOAT SIMULATOR"),
            new Entry("gozalo", "GOZALO"),
            new Entry("groovejam", "GROOVE JAM"),

            new Entry("hamood", "HAMOOD"),
            new Entry("hangloosecelebration", "HANG LOOSE CELEBRATION"),
            new Entry("havana", "HAVANA"),
            new Entry("headbanger", "HEAD BANGER"),
            new Entry("heynow", "HEY NOW!"),
            new Entry("hoppingdih", "HOPPING DIH"),
            new Entry("hotmarat", "HOT MARAT"),
            new Entry("houdini", "HOUDINI"),

            new Entry("indaparty", "IN DA PARTY"),
            new Entry("internetyamero", "INTERNET YAMERO"),
            new Entry("introducing", "INTRODUCING..."),
            new Entry("itsdynamite", "IT'S DYNAMITE!"),
            new Entry("jaywalking", "JAYWALKING"),
            new Entry("jumpstyle", "JUMPSTYLE"),
            new Entry("laidbackshuffle", "LAID BACK SHUFFLE"),
            new Entry("lastforever", "LAST FOREVER"),

            new Entry("lavish", "LAVISH"),
            new Entry("leanon", "LEAN ON"),
            new Entry("leavethedooropen", "LEAVE THE DOOR OPEN"),
            new Entry("lipsaremoving", "LIPS ARE MOVIN"),
            new Entry("locura", "LOCURA"),
            new Entry("lonelylonely", "LONELY LONELY"),
            new Entry("lushlife", "LUSH LIFE", true),
            new Entry("maps", "MAPS"),

            new Entry("marshwalk", "MARSH WALK"),
            new Entry("maskoff", "MASK OFF"),
            new Entry("mikulive", "MIKU LIVE"),
            new Entry("misstherage", "MISS THE RAGE"),
            new Entry("mrsaxobeat", "MR. SAXOBEAT"),
            new Entry("newthang", "NEW THANG"),
            new Entry("ninjastyle", "NINJA STYLE"),
            new Entry("nokiaparty", "NOKIA PARTY"),

            new Entry("nuthinbutagthang", "NUTHIN' BUT A G THANG"),
            new Entry("oldschool", "OLD SCHOOL"),
            new Entry("onthefloor", "ON THE FLOOR"),
            new Entry("overthetop", "OVER THE TOP"),
            new Entry("phoneitin", "PHONE IT IN"),
            new Entry("phonklessdance", "PHONKLESS DANCE"),
            new Entry("pickitup", "PICK IT UP"),
            new Entry("poki", "POKI"),

            new Entry("rambunctious", "RAMBUNCTIOUS"),
            new Entry("rebellious", "REBELLIOUS", true),
            new Entry("rockabye", "ROCKABYE"),
            new Entry("rushinaround", "RUSHIN' AROUND"),
            new Entry("sadcatdance", "SAD CAT DANCE"),
            new Entry("sar", "SAR DANCE"),
            new Entry("savage", "SAVAGE"),
            new Entry("senorita", "SENORITA"),

            new Entry("shimmer", "SHIMMER"),
            new Entry("shout", "SHOUT", true),
            new Entry("showstopper", "SHOWSTOPPER"),
            new Entry("sidehustle", "SIDE HUSTLE"),
            new Entry("signatureshuffle", "SIGNATURE SHUFFLE"),
            new Entry("slitherin", "SLITHERIN'"),
            new Entry("smoothmoves", "SMOOTH MOVES"),
            new Entry("smugdance", "SMUG DANCE"),

            new Entry("socialclimber", "SOCIAL CLIMBER"),
            new Entry("spookyscaryskeletons", "SPOOKY SCARY SKELETONS"),
            new Entry("springy", "SPRINGY"),
            new Entry("squashandstretch", "SQUASH & STRETCH"),
            new Entry("starpower", "STAR POWER"),
            new Entry("starlit", "STARLIT"),
            new Entry("stride", "STRIDE"),
            new Entry("stuck", "STUCK"),

            new Entry("sugaronmytongue", "SUGAR ON MY TONGUE"),
            new Entry("swalla", "SWALLA"),
            new Entry("sway", "SWAY"),
            new Entry("swipeit", "SWIPE IT"),
            new Entry("swolecat", "SWOLE CAT"),
            new Entry("takeonme", "TAKE ON ME"),
            new Entry("tekit", "TEKIT"),
            new Entry("tellurgirlfriend", "TELL UR GIRLFRIEND"),

            new Entry("temperature", "TEMPERATURE"),
            new Entry("thedancelaroi", "THE DANCE LAROI"),
            new Entry("thelook", "THE LOOK"),
            new Entry("thequickstyle", "THE QUICK STYLE"),
            new Entry("theworm", "THE WORM"),
            new Entry("tidy", "TIDY"),
            new Entry("tocatoca", "TOCA TOCA"),
            new Entry("toosieslide", "TOOSIE SLIDE"),

            new Entry("toxic", "TOXIC"),
            new Entry("triplet", "TRIPLET"),
            new Entry("trueheart", "TRUE HEART"),
            new Entry("twist", "TWIST"),
            new Entry("vegetablejuice", "VEGETABLE JUICE"),
            new Entry("verysneaky", "VERY SNEAKY"),
            new Entry("vibin", "VIBIN'"),
            new Entry("vivacious", "VIVACIOUS"),

            new Entry("wannaseeme", "WANNA SEE ME"),
            new Entry("workit", "WORK IT"),
            new Entry("workitout", "WORK IT OUT"),
            new Entry("youreawinner", "YOU'RE A WINNER"),
            new Entry("yrn", "YRN"),
        };
    }
}