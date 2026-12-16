using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace DSP_Game_Speed
{

    class UIPatch
    {
        private const int CustomSpeedKeyIndex = 3;

        public static RectTransform[] speedBtn = new RectTransform[3];
        public static UnityEngine.Color[] old = new Color[3];

        public static Text SpeedTxt;

        public static float curSpeed = 1;

        public static int keysPressed = 0;

        [HarmonyPatch(typeof(GameMain), "Begin"), HarmonyPostfix]
        public static void PostFix()
        {
            if (GameMain.instance != null)
            {
                Time.timeScale = curSpeed;
                
                if (GameObject.Find("Game Menu/button-1-bg") && !GameObject.Find("speed-btn-3"))
                {
                    RectTransform parent = GameObject.Find("Game Menu").GetComponent<RectTransform>();
                    RectTransform prefab = GameObject.Find("Game Menu/button-1-bg").GetComponent<RectTransform>();

                    GameObject versionText = GameObject.Find("version-text");
                    GameObject SpeedTxtGO = GameObject.Instantiate(versionText, GameObject.Find("Overlay Canvas/In Game").transform);
                    SpeedTxtGO.name = "speed-text";

                    Vector3 txtPos = versionText.transform.localPosition + new Vector3(0f, -50f, 0);
                    SpeedTxtGO.transform.localPosition = txtPos;
                    SpeedTxtGO.transform.localScale = versionText.transform.localScale;
                    SpeedTxt = SpeedTxtGO.GetComponent<Text>();

                    old[0] = prefab.transform.Find("button-1").GetComponent<TranslucentImage>().color; // background color
                    old[1] = prefab.transform.Find("circle").GetComponent<Image>().color; // circle border color
                    old[2] = prefab.transform.Find("button-1/icon").GetComponent<Image>().color; // png color

                    Vector3 newPos = GameObject.Find("Game Menu/button-1-bg").GetComponent<RectTransform>().localPosition;
                    newPos.x += 35f;
                    newPos.y -= 20f;

                    for (int i = 0; i < speedBtn.Length; i++)
                    {
                        // Setup game object
                        speedBtn[i] = GameObject.Instantiate<RectTransform>(prefab);
                        speedBtn[i].gameObject.name = $"speed-{i + 1}-btn";
                        speedBtn[i].GetComponent<UIButton>().tips.tipTitle = $"Game Speed ({i + 1}x)";
                        speedBtn[i].GetComponent<UIButton>().tips.tipText = $"Set game speed to {i + 1} x default";
                        speedBtn[i].GetComponent<UIButton>().tips.delay = 0f;
                       
                        //setup image 
                        speedBtn[i].transform.Find("button-1/icon").GetComponent<Image>().sprite = GetSprite(GameSpeed.speedIcon[i]);

                        // Setup parent and size
                        speedBtn[i].SetParent(parent);
                        speedBtn[i].localScale = new Vector3(0.35f, 0.35f, 0.35f);

                        // Setup position on UI        
                        speedBtn[i].localPosition = newPos;
                        newPos.x += 22f;
                        int temp = i;

                        // Add on click listener
                        // Remove other click(pointer down) events on button -- not implemented fully
                        speedBtn[i].GetComponent<UIButton>().OnPointerDown(null);
                        speedBtn[i].GetComponent<UIButton>().OnPointerEnter(null);
                        speedBtn[i].GetComponent<UIButton>().button.onClick.AddListener(() =>
                        {
                            SetGameSpeed(temp);
                        });
                    }
                }
            }
        }

        [HarmonyPatch(typeof(UIVersionText), "Refresh"), HarmonyPostfix]
        public static void AddToVersionText()
        {
            if (GameMain.isRunning)
            {
                if(SpeedTxt != null)
                    SpeedTxt.text = Time.timeScale.ToString() + "x";
            }
        }

        [HarmonyPatch(typeof(GameMain), "Update"), HarmonyPostfix]
        public static void PatchUpdate()
        {
            if (GameMain.isRunning)
            {
                if (Input.GetKeyDown(GameSpeed.comboKey) && keysPressed == 0)
                    keysPressed = 1;
                else if (keysPressed == 1)
                {
                    if (Input.GetKeyUp(GameSpeed.comboKey))
                    {
                        keysPressed = 0;
                    }
                    else
                    {
                        for (int i = 0; i < GameSpeed.speedKey.Length; i++)
                        {
                            if (!Input.GetKeyDown(GameSpeed.speedKey[i]))
                                continue;

                            switch (i)
                            {
                                case 0:
                                case 1:
                                case 2:
                                    SetGameSpeed(i);
                                    break;
                                case CustomSpeedKeyIndex:
                                    int customSpeed = GameSpeed.customGameSpeed.Value;
                                    SetGameSpeed((int)Time.timeScale != customSpeed ? customSpeed - 1 : 0);
                                    break;
                            }
                            break;
                        }
                    }
                }

                ReapplySpeedIfOverwritten();
            }
        }

        // Time.timeScale is a single global that any code can write, and the last
        // writer wins. The game (or another mod) can reset it, e.g. when leaving
        // construction mode (issue #14), and the mod would otherwise only write it
        // again on a button press or hotkey. Re-assert the selected speed once per
        // frame, with two exceptions:
        //  - Time.timeScale == 0 means something paused the game. Unity stops calling
        //    FixedUpdate at 0, so overriding it would unpause behind the player's back.
        //  - At 1x the mod stays out of the way entirely.
        private static void ReapplySpeedIfOverwritten()
        {
            const float PausedTimeScale = 0f;
            const float NormalSpeed = 1f;

            if (Mathf.Approximately(curSpeed, NormalSpeed))
                return;
            if (Time.timeScale <= PausedTimeScale)
                return;
            if (Mathf.Approximately(Time.timeScale, curSpeed))
                return;

            Time.timeScale = curSpeed;
        }

        public static void SetColors(RectTransform btn, bool active)
        {
            if (active)
            {
                btn.transform.Find("button-1").GetComponent<TranslucentImage>().color = new UnityEngine.Color(0f, 1f, 0f, 1f);
                btn.transform.Find("circle").GetComponent<Image>().color = new UnityEngine.Color(0f, 1f, 0f, 1f);
                btn.transform.Find("button-1/icon").GetComponent<Image>().color = new UnityEngine.Color(0f, 1f, 0f, 1f);
            }
            else
            {
                btn.transform.Find("button-1").GetComponent<TranslucentImage>().color = old[0];
                btn.transform.Find("circle").GetComponent<Image>().color = old[1];
                btn.transform.Find("button-1/icon").GetComponent<Image>().color = old[2];
            }
        }
        public static void SetGameSpeed(int speed)
        { 
            curSpeed = speed + 1;
            Time.timeScale = curSpeed;

            // The speed UI is built in the GameMain.Begin postfix, so it does not exist
            // yet when a hotkey is pressed in the main menu (issue #10). Use Unity's
            // overloaded == null rather than ?. so destroyed objects are skipped too.
            if (SpeedTxt != null)
                SpeedTxt.text = Time.timeScale.ToString() + "x";

            // reset all speed buttons
            for (int i = 0; i < speedBtn.Length; i++)
            {
                if (speedBtn[i] == null)
                    continue;

                speedBtn[i].GetComponent<UIButton>().ResetTipDelay();
                SetColors(speedBtn[i], false);
            }
            // for all non-custom speed settings, set color to active
            if (speed > 0 && speed < 3 && speedBtn[speed] != null)
                SetColors(speedBtn[speed], true);

        }

        public static Sprite GetSprite(byte[] buffer)
        {
            Texture2D tex = new Texture2D(48, 48, TextureFormat.RGBA32, false);

            tex.LoadRawTextureData(buffer);
            tex.name = "speed-icon";
            tex.Apply();

            return Sprite.Create(tex, new Rect(0f, 0f, 48f, 48f), new Vector2(0f, 0f), 1000);
        }


    }
}
