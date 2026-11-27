using System.Collections;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Gossnab
{
    public class SelfTestHarness : MonoBehaviour
    {
        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(System.IntPtr hWnd, System.IntPtr hWndInsertAfter,
            int x, int y, int cx, int cy, uint flags);

        private const uint SwpNoZOrder = 0x0004;
        private const uint SwpNoActivate = 0x0010;
        private const uint SwpShowWindow = 0x0040;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            var args = System.Environment.GetCommandLineArgs();
            bool run = false;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-autotest") run = true;
            }
            if (!run) return;
            var go = new GameObject("SELF_TEST_HARNESS");
            go.AddComponent<SelfTestHarness>();
        }

        private static bool ParkWindow()
        {
            try
            {
                var process = System.Diagnostics.Process.GetCurrentProcess();
                if (process.MainWindowHandle != System.IntPtr.Zero)
                {
                    SetWindowPos(process.MainWindowHandle, System.IntPtr.Zero, -12000, -12000, 1600, 900,
                        SwpNoZOrder | SwpNoActivate | SwpShowWindow);
                    return true;
                }
            }
            catch
            {
                // The test can still run if the window handle is unavailable.
            }
            return false;
        }

        private IEnumerator Start()
        {
            yield return null;
#if !UNITY_EDITOR
            for (int i = 0; i < 30; i++)
            {
                if (ParkWindow()) break;
                yield return new WaitForSecondsRealtime(0.05f);
            }
#endif
            yield return new WaitForSeconds(2.0f);
            Capture("01_main_menu");
            yield return EndOfFrame();
            yield return null;

            var gm = GameManager.Instance;
            if (gm == null)
            {
                Debug.LogError("SELFTEST: no GameManager");
                QuitTest();
                yield break;
            }

            gm.UI.ShowDifficulty();
            yield return new WaitForSeconds(0.5f);
            Capture("00_difficulty");
            yield return EndOfFrame();
            yield return null;
            gm.UI.ShowDifficultyDetails();
            yield return new WaitForSeconds(0.5f);
            Capture("00b_difficulty_details");
            yield return EndOfFrame();
            yield return null;
            gm.UI.HideDifficultyDetails();
            yield return new WaitForSeconds(0.2f);
            gm.UI.ChooseDifficulty(Difficulty.Normal);
            yield return new WaitForSeconds(0.3f);
            gm.UI.FinishTutorialChoice(true);
            yield return new WaitForSeconds(0.3f);

            gm.UI.ShowIntro();
            yield return new WaitForSeconds(1.0f);
            Capture("02_story");
            yield return EndOfFrame();
            yield return null;
            Debug.Log("SELFTEST: font=" + WarehouseBuilder.UiFont.name + " audio=" +
                      (gm.Audio != null ? "yes" : "no"));

            gm.BeginShift();
            yield return new WaitForSeconds(2.0f);
            Capture("03_gameplay");
            yield return EndOfFrame();
            yield return null;

            gm.Health = 20f;
            yield return new WaitForSeconds(0.25f);
            Capture("21_low_health");
            yield return EndOfFrame();
            yield return null;
            gm.Health = 100f;
            yield return null;

            // Close-up of the requested package and rack labels.
            if (gm.NormalOrder != null && gm.NormalOrder.Target != null && gm.Player != null)
            {
                var target = gm.NormalOrder.Target;
                var cam = gm.Player.PlayerCamera.transform;
                Vector3 oldPos = cam.position;
                Quaternion oldRot = cam.rotation;
                gm.Player.enabled = false;
                Vector3 side = target.transform.position.x < 0f ? Vector3.right : Vector3.left;
                Vector3 camPos = target.transform.position + Vector3.back * 3.4f + Vector3.up * 1.35f;
                cam.position = camPos;
                cam.rotation = Quaternion.LookRotation(target.transform.position + Vector3.up * 0.2f - camPos);
                yield return new WaitForSeconds(0.25f);
                Capture("04_closeup");
                yield return EndOfFrame();
                cam.position = oldPos;
                cam.rotation = oldRot;
                gm.Player.enabled = true;
                yield return null;
            }

            gm.HasJournal = true;
            gm.UI.OpenJournal();
            yield return new WaitForSeconds(0.4f);
            Capture("05_journal");
            yield return EndOfFrame();
            yield return null;
            gm.UI.CloseJournal();
            yield return null;

            gm.OpenShop();
            yield return new WaitForSeconds(0.4f);
            Capture("06_shop");
            yield return EndOfFrame();
            yield return null;
            gm.UI.CloseShop();
            yield return null;

            gm.UI.OpenPause();
            yield return new WaitForSeconds(0.3f);
            Capture("07_pause");
            yield return EndOfFrame();
            yield return null;
            gm.Audio.SetMusicVolume(0.58f);
            gm.Audio.SetSfxVolume(0.82f);
            gm.UI.OpenSettings(true);
            yield return new WaitForSeconds(0.3f);
            Capture("08_settings");
            yield return EndOfFrame();
            yield return null;
            gm.UI.CloseSettings();
            gm.UI.ClosePause();
            yield return null;

            var normalPackage = gm.ActivePackages.Find(p => p != null && p.Info.Trait == CargoTrait.Normal &&
                                                            !p.IsOnConveyor && !p.OnEquipment && p.Slot != null);
            if (normalPackage != null)
            {
                normalPackage.transform.SetParent(gm.PackageRoot, true);
                normalPackage.transform.position = gm.Player.transform.position +
                                                   gm.Player.transform.forward * 2.0f + Vector3.up * 1.3f;
                var pickMethod = typeof(PlayerController).GetMethod("PickUp", BindingFlags.Instance | BindingFlags.NonPublic);
                if (pickMethod != null) pickMethod.Invoke(gm.Player, new object[] { normalPackage });
                gm.Player.DebugHoldCarried();
                yield return new WaitForSeconds(0.8f);
                Debug.Log("SELFTEST: carry distance=" +
                          Vector3.Distance(gm.Player.PlayerCamera.transform.position, normalPackage.transform.position)
                              .ToString("0.00") +
                          " dy=" + (normalPackage.transform.position.y -
                                    gm.Player.PlayerCamera.transform.position.y).ToString("0.00") +
                          " collider=" + normalPackage.CarryCollisionsEnabled +
                          " gravity=" + normalPackage.CarryGravityEnabled +
                          " weight=" + normalPackage.Info.Weight.ToString("0") +
                          " mass=" + normalPackage.Body.mass.ToString("0.0") +
                          " markerDist=" + Vector3.Distance(gm.Player.CarryAnchorPosition,
                              normalPackage.transform.position).ToString("0.00"));
                Capture("13_carry");
                yield return EndOfFrame();
                yield return null;
                gm.Player.DebugReleaseCarried();
                yield return new WaitForSeconds(0.3f);
            }

            var order = gm.NormalOrder;
            if (order != null && order.Target != null)
            {
                var package = order.Target;
                package.transform.SetParent(gm.PackageRoot, true);
                package.transform.position = new Vector3(0f, gm.Conveyor.TopY + package.Size.y * 0.5f + 0.7f, -10f);
                package.Release(new Vector3(0f, -2.5f, 0f), false);
                Debug.Log("SELFTEST: dropped package #" + package.Info.Number + " onto the belt");
            }

            yield return new WaitForSeconds(2.2f);
            if (order != null && order.Target != null)
            {
                Debug.Log("SELFTEST: belt result money=" + gm.Money + " delivered=" + gm.Delivered +
                          " z=" + order.Target.transform.position.z.ToString("0.0") +
                          " onBelt=" + order.Target.IsOnConveyor);
            }
            Capture("09_delivered");
            yield return EndOfFrame();
            yield return null;

            if (gm.World.ShopMarker != null && gm.World.ShopMarker.gameObject.activeInHierarchy && gm.Player != null)
            {
                var cam = gm.Player.PlayerCamera.transform;
                Vector3 oldPos = cam.position;
                Quaternion oldRot = cam.rotation;
                gm.Player.enabled = false;
                cam.position = gm.Player.transform.position + Vector3.up * 1.62f;
                cam.rotation = Quaternion.LookRotation(new Vector3(-17.8f, 5.8f, -20.5f) - cam.position);
                yield return new WaitForSeconds(0.3f);
                Capture("10_shop_marker");
                yield return EndOfFrame();
                yield return null;
                cam.position = oldPos;
                cam.rotation = oldRot;
                gm.Player.enabled = true;
                yield return null;
            }

            var premiumMethod = typeof(GameManager).GetMethod("TriggerPremiumOrder", BindingFlags.Instance | BindingFlags.NonPublic);
            if (premiumMethod != null)
            {
                premiumMethod.Invoke(gm, null);
                yield return new WaitForSeconds(0.4f);
                Capture("11_premium_event");
                yield return EndOfFrame();
                yield return null;
                gm.UI.CloseEvent();
                if (gm.World.ShopMarker != null) gm.World.ShopMarker.SetVisible(false);
                yield return new WaitForSeconds(0.4f);
                Capture("12_premium_hud");
                yield return EndOfFrame();
                yield return null;
            }

            yield return new WaitForSeconds(0.5f);
            gm.DebugGiveAll();
            yield return new WaitForSeconds(0.5f);

            if (gm.Player != null)
            {
                var cam = gm.Player.PlayerCamera.transform;
                Vector3 oldPos = cam.position;
                Quaternion oldRot = cam.rotation;
                gm.Player.enabled = false;
                cam.position = new Vector3(-1.5f, 2.0f, -14.5f);
                cam.rotation = Quaternion.LookRotation(
                    new Vector3(-6.2f, 0.65f, -18.5f) - cam.position);
                yield return new WaitForSeconds(0.3f);
                CaptureCamera("15_rohlja");
                yield return EndOfFrame();
                yield return null;
                cam.position = oldPos;
                cam.rotation = oldRot;
                gm.Player.enabled = true;
                yield return null;
            }

            if (gm.HasForklift && gm.Player != null)
            {
                var cam = gm.Player.PlayerCamera.transform;
                Vector3 oldPos = cam.position;
                Quaternion oldRot = cam.rotation;
                gm.Player.enabled = false;
                cam.position = new Vector3(8.6f, 1.8f, -21.6f);
                cam.rotation = Quaternion.LookRotation(
                    new Vector3(5.5f, 1.0f, -24.5f) - cam.position);
                yield return new WaitForSeconds(0.3f);
                CaptureCamera("16_forklift");
                yield return EndOfFrame();
                yield return null;
                cam.position = oldPos;
                cam.rotation = oldRot;
                gm.Player.enabled = true;
                yield return null;
            }

            if (gm.Colleague != null && gm.Player != null)
            {
                var cam = gm.Player.PlayerCamera.transform;
                Vector3 oldPos = cam.position;
                Quaternion oldRot = cam.rotation;
                gm.Player.enabled = false;
                cam.position = new Vector3(-13.8f, 1.75f, -25.1f);
                cam.rotation = Quaternion.LookRotation(
                    new Vector3(-18.35f, 1.3f, -28.75f) - cam.position);
                yield return new WaitForSeconds(0.3f);
                CaptureCamera("18_koly");
                yield return EndOfFrame();
                yield return null;
                cam.position = oldPos;
                cam.rotation = oldRot;
                gm.Player.enabled = true;
                yield return null;
            }

            var heavyPackage = gm.ActivePackages.Find(p => p != null && p.Info.Trait == CargoTrait.Heavy &&
                !p.IsOnConveyor && !p.OnEquipment);
            if (heavyPackage != null && gm.Colleague != null)
            {
                gm.NormalOrder = new Order
                {
                    Target = heavyPackage,
                    Duration = 90f,
                    TimeLeft = 90f,
                    StartedAt = Time.time
                };
                gm.Money += 600;
                bool hired = gm.TryHireColleague();
                yield return new WaitForSeconds(2f);
                Debug.Log("SELFTEST: koly hired=" + hired + " busy=" + gm.Colleague.Busy +
                          " target=" + (gm.ColleagueTarget != null) + " delivered=" + gm.Delivered);
                bool carryLogged = false;
                float waited = 0f;
                while (waited < 30f && gm.Colleague.Busy)
                {
                    waited += Time.deltaTime;
                    if (!carryLogged && gm.ColleagueTarget != null && gm.ColleagueTarget.OnEquipment)
                    {
                        carryLogged = true;
                        yield return new WaitForSeconds(1.2f);
                        if (gm.ColleagueTarget != null)
                        {
                            float cargoDistance = Vector3.Distance(gm.ColleagueTarget.transform.position,
                                gm.Colleague.transform.position);
                            Debug.Log("SELFTEST: kolyCarry onEquipment=true dist=" +
                                      cargoDistance.ToString("0.00"));
                        }
                    }
                    yield return null;
                }
                Debug.Log("SELFTEST: kolyAfter busy=" + gm.Colleague.Busy +
                          " delivered=" + gm.Delivered + " newNormal=" + (gm.NormalOrder != null));
            }

            if (gm.HasLadder && !gm.IsLadderDeployed)
            {
                if (gm.UI.IsEventOpen) gm.UI.CloseEvent();
                bool placed = gm.DeployLadder(new Vector3(2.2f, 0f, gm.Conveyor.StartZ + 5f));
                yield return new WaitForSeconds(0.4f);
                Debug.Log("SELFTEST: ladder=" + placed + " deployed=" + gm.IsLadderDeployed +
                          " playerY=" + gm.Player.transform.position.y.ToString("0.00") +
                          " bridgeTop=" + (gm.DeployedLadder != null
                              ? gm.DeployedLadder.BridgeTopY.ToString("0.00")
                              : "-"));
                Capture("14_ladder");
                yield return EndOfFrame();
                yield return null;
            }

            Debug.Log("SELFTEST: equipment=" + gm.EquipmentObjects.Count);

            if (gm.IsLadderDeployed)
            {
                if (gm.UI.IsEventOpen) gm.UI.CloseEvent();
                gm.Player.SeatOnLadder(new Vector3(2.8f, 0.12f, gm.Conveyor.StartZ + 5f), 90f);
                yield return new WaitForSeconds(1.4f);
                Debug.Log("SELFTEST: ladderReturned=" + (!gm.IsLadderDeployed));
            }

            // Screenshot captures take a few extra seconds: stop timers so they do not add penalties.
            gm.NormalOrder = null;
            gm.PremiumOrder = null;
            yield return CaptureTutorialPackages();

            if (gm.Player != null)
            {
                gm.DebugShowCameras();
                var cam = gm.Player.PlayerCamera.transform;
                Vector3 oldPos = cam.position;
                Quaternion oldRot = cam.rotation;
                gm.Player.enabled = false;
                cam.position = new Vector3(-15.8f, 4.6f, -28.4f);
                cam.rotation = Quaternion.LookRotation(
                    new Vector3(-19.4f, 6.1f, -30.2f) - cam.position);
                yield return new WaitForSeconds(0.3f);
                CaptureCamera("17_security_camera");
                yield return EndOfFrame();
                yield return null;

                cam.position = new Vector3(0f, 2.4f, -36.2f);
                cam.rotation = Quaternion.LookRotation(new Vector3(0f, 3.6f, -31f) - cam.position);
                yield return new WaitForSeconds(0.3f);
                CaptureCamera("19_text_occlusion");
                yield return EndOfFrame();
                yield return null;

                cam.position = oldPos;
                cam.rotation = oldRot;
                gm.Player.enabled = true;
                yield return null;
            }

            yield return TestPremiumComplaints(gm);

            for (int eventIndex = 0; eventIndex < 5; eventIndex++)
            {
                gm.DebugTriggerHardcoreEvent(eventIndex);
                yield return new WaitForSeconds(0.15f);
                if (gm.UI.IsEventOpen) gm.UI.CloseEvent();
                yield return null;
            }
            Debug.Log("SELFTEST: hardcoreEvents=ok");

            gm.DebugTriggerPvzEventForTest();
            yield return new WaitForSeconds(0.2f);
            if (gm.UI.IsEventOpen) gm.UI.CloseEvent();
            yield return new WaitForSeconds(2.6f);
            Debug.Log("SELFTEST: pvzActive=" + gm.PvzActive +
                      " order=" + (gm.PvzOrder != null));

            if (gm.PvzOrder != null && gm.Player != null)
            {
                var cam = gm.Player.PlayerCamera.transform;
                Vector3 oldPos = cam.position;
                Quaternion oldRot = cam.rotation;
                gm.Player.enabled = false;
                cam.position = new Vector3(13.6f, 1.8f, -23f);
                cam.rotation = Quaternion.LookRotation(
                    new Vector3(18.7f, 1.3f, -23f) - cam.position);
                yield return new WaitForSeconds(0.3f);
                CaptureCamera("20_pvz");
                yield return EndOfFrame();
                yield return null;
                cam.position = oldPos;
                cam.rotation = oldRot;
                gm.Player.enabled = true;
                yield return null;

                for (int i = 0; i < 30 && gm.UI.IsBlocking; i++)
                {
                    gm.UI.CloseEvent();
                    gm.UI.CloseShop();
                    gm.UI.CloseJournal();
                    gm.UI.CloseSettings();
                    gm.UI.ClosePause();
                    yield return new WaitForSecondsRealtime(0.05f);
                }
                var pvzTarget = gm.PvzOrder.Target;
                gm.Player.enabled = false;
                gm.Player.transform.position = new Vector3(16.2f, 0.3f, -23f);
                gm.Player.enabled = true;
                yield return null;
                var pickMethod = typeof(PlayerController).GetMethod("PickUp",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                if (pickMethod != null) pickMethod.Invoke(gm.Player, new object[] { pvzTarget });
                yield return null;
                float pvzDistance = Vector3.Distance(
                    new Vector3(gm.Player.transform.position.x, 0f, gm.Player.transform.position.z),
                    new Vector3(gm.World.PvzPoint.x, 0f, gm.World.PvzPoint.z));
                Debug.Log("SELFTEST: pvz handover prep dist=" + pvzDistance.ToString("0.00") +
                          " carried=" + (gm.Player.CarriedPackage == pvzTarget) +
                          " prompt=" + gm.Player.HasPrompt + " [" + gm.Player.PromptText + "]" +
                          " canPlay=" + gm.CanPlay + " blocking=" + gm.UI.IsBlocking +
                          " started=" + gm.Started + " over=" + gm.IsGameOver +
                          " targetMatch=" + (gm.PvzOrder != null && gm.PvzOrder.Target == pvzTarget) +
                          " pvzActive=" + gm.PvzActive);
                gm.Player.DebugForceInteract();
                yield return null;
                yield return new WaitForSeconds(0.2f);
                Debug.Log("SELFTEST: pvz handover result delivered=" + gm.PvzDelivered +
                          " order=" + (gm.PvzOrder != null) +
                          " carried=" + (gm.Player.CarriedPackage != null));
            }

            Debug.Log("SELFTEST: DONE money=" + gm.Money + " delivered=" + gm.Delivered + " errors=" + gm.Errors);
            QuitTest();
        }

        private static void QuitTest()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
            UnityEditor.EditorApplication.Exit(0);
#else
            Application.Quit();
#endif
        }

        private IEnumerator TestPremiumComplaints(GameManager gm)
        {
            if (gm == null) yield break;
            int oldMoney = gm.Money;
            var p1 = gm.CreateTutorialPackage(CargoTrait.Premium, new Vector3(-2f, 0f, -8f), 0f);
            var p2 = gm.CreateTutorialPackage(CargoTrait.Premium, new Vector3(-2f, 0f, -6f), 0f);
            var p3 = gm.CreateTutorialPackage(CargoTrait.Premium, new Vector3(-2f, 0f, -4f), 0f);
            gm.PremiumOrder = new Order { Target = p1, IsPremium = true, Duration = 999f, TimeLeft = 999f };
            gm.HandlePremiumImpact(p1, 8f);
            bool firstWarning = !gm.PremiumWarningShown;
            yield return new WaitForSeconds(1.3f);
            gm.PremiumOrder = new Order { Target = p2, IsPremium = true, Duration = 999f, TimeLeft = 999f };
            gm.HandlePremiumImpact(p2, 8f);
            bool secondWarning = gm.PremiumWarningShown && gm.PremiumDoublePenalty;
            if (gm.UI.IsEventOpen) gm.UI.CloseEvent();
            yield return new WaitForSeconds(1.3f);
            int beforeFine = gm.Money;
            gm.PremiumOrder = new Order { Target = p3, IsPremium = true, Duration = 999f, TimeLeft = 999f };
            gm.HandlePremiumImpact(p3, 8f);
            bool fined = gm.Money <= beforeFine - 1000;
            gm.PremiumOrder = null;
            gm.Money = oldMoney;
            if (p1 != null) Object.Destroy(p1.gameObject);
            if (p2 != null) Object.Destroy(p2.gameObject);
            if (p3 != null) Object.Destroy(p3.gameObject);
            Debug.Log("SELFTEST: premium firstWarning=" + firstWarning + " secondWarning=" + secondWarning +
                      " fined=" + fined);
            yield return null;
        }

        private IEnumerator CaptureTutorialPackages()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Player == null || gm.Player.PlayerCamera == null) yield break;
            var cam = gm.Player.PlayerCamera;
            Vector3 oldPos = cam.transform.position;
            Quaternion oldRot = cam.transform.rotation;
            gm.Player.enabled = false;

            Vector3 spawn = new Vector3(-10.4f, 0f, -6.5f);
            yield return CaptureTrait(gm, cam, CargoTrait.Normal, "trait_normal", spawn);
            yield return CaptureTrait(gm, cam, CargoTrait.Heavy, "trait_heavy", spawn);
            yield return CaptureTrait(gm, cam, CargoTrait.Glass, "trait_glass", spawn);
            yield return CaptureTrait(gm, cam, CargoTrait.Fragile, "trait_fragile", spawn);
            yield return CaptureTrait(gm, cam, CargoTrait.Radioactive, "trait_radioactive", spawn);
            yield return CaptureTrait(gm, cam, CargoTrait.Contraband, "trait_contraband", spawn);
            yield return CaptureTrait(gm, cam, CargoTrait.Valuable, "trait_valuable", spawn);
            yield return CaptureTrait(gm, cam, CargoTrait.Premium, "trait_premium", spawn);

            cam.transform.position = oldPos;
            cam.transform.rotation = oldRot;
            gm.Player.enabled = true;
            yield return null;
        }

        private IEnumerator CaptureTrait(GameManager gm, Camera cam, CargoTrait trait,
            string name, Vector3 spawn)
        {
            var package = gm.CreateTutorialPackage(trait, spawn, 90f);
            if (package == null) yield break;

            Vector3 grounded = package.transform.position;
            grounded.y = package.Size.y * 0.5f + 0.02f;
            package.transform.position = grounded;
            var billboard = package.transform.Find("PACKAGE_NUMBER");
            if (billboard != null) billboard.gameObject.SetActive(false);
            yield return null;

            Vector3 dir = Quaternion.Euler(0f, 90f, 0f) * Vector3.forward;
            Vector3 focus = package.transform.position;
            Vector3 camPos = focus + dir * (package.Size.x * 1.55f + 0.45f) +
                             Vector3.up * (package.Size.y * 0.35f + 0.55f);
            cam.transform.position = camPos;
            cam.transform.rotation = Quaternion.LookRotation(focus - camPos, Vector3.up);
            yield return new WaitForSeconds(0.12f);

            CaptureCamera(name);
            yield return EndOfFrame();
            Object.Destroy(package.gameObject);
            yield return null;
        }

        private static IEnumerator EndOfFrame()
        {
#if UNITY_EDITOR
            yield return null;
#else
            yield return new WaitForEndOfFrame();
#endif
        }

        private void Capture(string name)
        {
            string path = Application.temporaryCachePath + "/gossnab_" + name + ".png";
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log("SELFTEST_CAPTURE " + path);
        }

        private void CaptureCamera(string name)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Player == null || gm.Player.PlayerCamera == null) return;
            var cam = gm.Player.PlayerCamera;
            var oldTarget = cam.targetTexture;
            var oldActive = RenderTexture.active;
            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            tex.Apply();
            RenderTexture.active = oldActive;
            cam.targetTexture = oldTarget;
            string path = Application.temporaryCachePath + "/gossnab_" + name + ".png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.Destroy(rt);
            Object.Destroy(tex);
            Debug.Log("SELFTEST_CAPTURE_CAMERA " + path);
        }
    }
}
