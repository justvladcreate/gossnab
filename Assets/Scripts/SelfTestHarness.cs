using System.Collections;
using System.Reflection;
using System.Runtime.InteropServices;
using UnityEngine;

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
            for (int i = 0; i < 30; i++)
            {
                if (ParkWindow()) break;
                yield return new WaitForSecondsRealtime(0.05f);
            }
            yield return new WaitForSeconds(2.0f);
            Capture("01_main_menu");
            yield return new WaitForEndOfFrame();
            yield return null;

            var gm = GameManager.Instance;
            if (gm == null)
            {
                Debug.LogError("SELFTEST: no GameManager");
                Application.Quit();
                yield break;
            }

            gm.UI.ShowIntro();
            yield return new WaitForSeconds(1.0f);
            Capture("02_story");
            yield return new WaitForEndOfFrame();
            yield return null;
            Debug.Log("SELFTEST: font=" + WarehouseBuilder.UiFont.name + " audio=" +
                      (gm.Audio != null ? "yes" : "no"));

            gm.BeginShift();
            yield return new WaitForSeconds(2.0f);
            Capture("03_gameplay");
            yield return new WaitForEndOfFrame();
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
                yield return new WaitForEndOfFrame();
                cam.position = oldPos;
                cam.rotation = oldRot;
                gm.Player.enabled = true;
                yield return null;
            }

            gm.UI.OpenJournal();
            yield return new WaitForSeconds(0.4f);
            Capture("05_journal");
            yield return new WaitForEndOfFrame();
            yield return null;
            gm.UI.CloseJournal();
            yield return null;

            gm.OpenShop();
            yield return new WaitForSeconds(0.4f);
            Capture("06_shop");
            yield return new WaitForEndOfFrame();
            yield return null;
            gm.UI.CloseShop();
            yield return null;

            gm.UI.OpenPause();
            yield return new WaitForSeconds(0.3f);
            Capture("07_pause");
            yield return new WaitForEndOfFrame();
            yield return null;
            gm.UI.OpenSettings(true);
            yield return new WaitForSeconds(0.3f);
            Capture("08_settings");
            yield return new WaitForEndOfFrame();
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
                yield return new WaitForEndOfFrame();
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
            yield return new WaitForEndOfFrame();
            yield return null;

            if (gm.World.ShopMarker != null && gm.World.ShopMarker.gameObject.activeInHierarchy && gm.Player != null)
            {
                var cam = gm.Player.PlayerCamera.transform;
                Vector3 oldPos = cam.position;
                Quaternion oldRot = cam.rotation;
                gm.Player.enabled = false;
                cam.position = gm.Player.transform.position + Vector3.up * 1.62f;
                cam.rotation = Quaternion.LookRotation(new Vector3(-11.5f, 5.8f, -20.5f) - cam.position);
                yield return new WaitForSeconds(0.3f);
                Capture("10_shop_marker");
                yield return new WaitForEndOfFrame();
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
                yield return new WaitForEndOfFrame();
                yield return null;
                gm.UI.CloseEvent();
                if (gm.World.ShopMarker != null) gm.World.ShopMarker.SetVisible(false);
                yield return new WaitForSeconds(0.4f);
                Capture("12_premium_hud");
                yield return new WaitForEndOfFrame();
                yield return null;
            }

            yield return new WaitForSeconds(0.5f);
            gm.DebugGiveAll();
            yield return new WaitForSeconds(0.5f);

            if (gm.HasLadder && !gm.IsLadderDeployed)
            {
                bool placed = gm.DeployLadder(new Vector3(2.2f, 0f, gm.Conveyor.StartZ + 5f));
                yield return new WaitForSeconds(0.4f);
                Debug.Log("SELFTEST: ladder=" + placed + " deployed=" + gm.IsLadderDeployed +
                          " playerY=" + gm.Player.transform.position.y.ToString("0.00") +
                          " bridgeTop=" + (gm.DeployedLadder != null
                              ? gm.DeployedLadder.BridgeTopY.ToString("0.00")
                              : "-"));
                Capture("14_ladder");
                yield return new WaitForEndOfFrame();
                yield return null;
            }

            Debug.Log("SELFTEST: equipment=" + gm.EquipmentObjects.Count);

            if (gm.IsLadderDeployed)
            {
                gm.Player.SeatOnLadder(new Vector3(2.8f, 0.12f, gm.Conveyor.StartZ + 5f), 90f);
                yield return new WaitForSeconds(1.0f);
                Debug.Log("SELFTEST: ladderReturned=" + (!gm.IsLadderDeployed));
            }

            Debug.Log("SELFTEST: DONE money=" + gm.Money + " delivered=" + gm.Delivered + " errors=" + gm.Errors);
            Application.Quit();
        }

        private void Capture(string name)
        {
            string path = Application.temporaryCachePath + "/gossnab_" + name + ".png";
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log("SELFTEST_CAPTURE " + path);
        }
    }
}
