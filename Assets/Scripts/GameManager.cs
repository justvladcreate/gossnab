using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Gossnab
{
    public class GameManager : MonoBehaviour
    {
        public Difficulty CurrentDifficulty = Difficulty.Normal;
        public static GameManager Instance;

        public WarehouseWorld World;
        public PlayerController Player;
        public UIManager UI;
        public AudioManager Audio;
        public Transform PackageRoot;
        public ConveyorBelt Conveyor;

        public readonly List<Package> ActivePackages = new List<Package>();
        public readonly List<ShopItemDef> ShopItems = new List<ShopItemDef>();
        public readonly List<EquipmentObject> EquipmentObjects = new List<EquipmentObject>();

        public Order NormalOrder;
        public Order PremiumOrder;
        public Order PvzOrder;

        public bool Started;
        public bool IsGameOver;
        public bool Won;
        public int Money;
        public int Delivered;
        public int Errors;
        public int MaxErrors
        {
            get { return CurrentDifficulty == Difficulty.Easy ? 7 : CurrentDifficulty == Difficulty.Hard ? 4 : 5; }
        }
        public int TargetDeliveries
        {
            get
            {
                switch (CurrentDifficulty)
                {
                    case Difficulty.Easy: return 30;
                    case Difficulty.Hard: return 100;
                    default: return 50;
                }
            }
        }
        public bool IsHardcore { get { return CurrentDifficulty == Difficulty.Hard; } }
        public bool BossComplaintsEnabled { get { return CurrentDifficulty != Difficulty.Easy; } }
        public bool CamerasEnabled { get { return CurrentDifficulty != Difficulty.Easy; } }
        public bool GlassAllowed { get { return CurrentDifficulty != Difficulty.Easy; } }
        public float FineMultiplier { get { return CurrentDifficulty == Difficulty.Easy ? 0.8f : 1f; } }
        public float HeavyInjuryDamage { get { return CurrentDifficulty == Difficulty.Easy ? 20f : 40f; } }
        public float ContrabandStartRisk
        {
            get
            {
                switch (CurrentDifficulty)
                {
                    case Difficulty.Easy: return 0.02f;
                    case Difficulty.Hard: return 0.10f;
                    default: return 0.03f;
                }
            }
        }
        public float ValuableTheftChance
        {
            get { return CurrentDifficulty == Difficulty.Hard ? 0.15f : 0.05f; }
        }
        public float RegularTheftChance
        {
            get
            {
                switch (CurrentDifficulty)
                {
                    case Difficulty.Easy: return 0.02f;
                    case Difficulty.Hard: return 0.07f;
                    default: return 0.03f;
                }
            }
        }
        public float TheftRiskStep
        {
            get { return CurrentDifficulty == Difficulty.Hard ? 0.03f : CurrentDifficulty == Difficulty.Easy ? 0.01f : 0.015f; }
        }
        public float IdlePenaltyPerSecond { get { return CurrentDifficulty == Difficulty.Hard ? 3f : 2f; } }
        public bool KolyAcceptsAnyGoods { get { return CurrentDifficulty != Difficulty.Hard || HasKolyUpgrade; } }
        public int InitialColleaguePrice { get { return CurrentDifficulty == Difficulty.Hard ? 20 : 10; } }
        public int ForkliftPrice { get { return CurrentDifficulty == Difficulty.Hard ? 5000 : 3000; } }
        public float ShopPriceMultiplier { get { return CurrentDifficulty == Difficulty.Hard ? 1.15f : 1f; } }
        public float ExtraTraitChance { get { return CurrentDifficulty == Difficulty.Hard ? 0.3f : 0f; } }
        public float NormalOrderBase { get { return CurrentDifficulty == Difficulty.Easy ? 120f : CurrentDifficulty == Difficulty.Hard ? 60f : 90f; } }
        public float PremiumOrderBase { get { return CurrentDifficulty == Difficulty.Easy ? 60f : CurrentDifficulty == Difficulty.Hard ? 20f : 38f; } }
        public float OrderTimeScale
        {
            get
            {
                int target = TargetDeliveries;
                float progress = target > 0 ? (float)Delivered / target : 0f;
                float scale = progress >= 2f / 3f ? 0.8f :
                    progress >= 1f / 3f ? 0.9f : 1f;
                if (CurrentDifficulty == Difficulty.Hard && Delivered >= 90) scale *= 0.85f;
                return scale;
            }
        }
        public float PremiumDelayMultiplier { get { return CurrentDifficulty == Difficulty.Hard ? 1.4f : 1f; } }
        public float StaminaBase { get { return CurrentDifficulty == Difficulty.Easy ? 120f : 100f; } }
        public float StaminaMax
        {
            get
            {
                float baseMax = StaminaBase + (HasEnergyDrink ? 100f : 0f);
                return HerniaActive ? baseMax * 0.5f : baseMax;
            }
        }
        public float TheftRiskBonus;
        public float Health = 100f;
        public bool ModalTutorialsEnabled = true;
        public float Stamina = 100f;
        public bool HasEnergyDrink;

        public bool HasRohlja;
        public bool HasHazmat;
        public bool HasCart;
        public bool HasSneakers;
        public bool HasLadder;
        public EquipmentObject DeployedLadder;
        public bool IsLadderDeployed { get { return DeployedLadder != null; } }
        private float _ladderOffGrace;
        public bool HasVest;
        public bool HasCap;
        public bool HasDetector;
        public bool HasPhone;
        public bool HasTablet;
        public bool HasJournal;
        public bool HasForklift;
        public int Pills;
        public int ColleagueHires;
        public int ColleaguePrice = 10;
        public ColleagueActor Colleague;
        public Package ColleagueTarget;

        public int PremiumDamageHits;
        public bool PremiumWarningShown;
        public bool PremiumDoublePenalty;
        public bool CamerasActive;
        public bool SlowWorkerWarningShown;
        public bool ScannerSystemActive;
        public bool ScannerOwned;
        public bool AutoScannerOwned;
        public bool SealedRacksActive;
        public bool HerniaActive;
        public bool KolyFired;
        public bool HasForkliftUpgrade;
        public bool HasKolyUpgrade;
        public bool HardcoreEventTriggered;
        public bool SecondHardcoreEventTriggered;
        public int HardcoreEventIndex = -1;
        public bool PvzActive;
        public bool PvzCameraUpgrade;
        public bool PvzFittingUpgrade;
        public int PvzDelivered;
        private float _nextPvzDelay;
        public int SealCleanDeliveries;
        public int SealCleanTarget = 10;
        public readonly HashSet<string> SealedRacks = new HashSet<string>();
        public readonly HashSet<string> CountedRacks = new HashSet<string>();
        private readonly Dictionary<string, HashSet<int>> _rackCountedPackages =
            new Dictionary<string, HashSet<int>>();
        private int _sealErrorsAtStart;

        public float ContrabandRisk = 0.03f;
        public bool TutorialShopPending;

        public float BreakChanceMultiplier { get { return HasCap ? 0.85f : 1f; } }
        public float SpeedMultiplier { get { return HasVest ? 1.1f : 1f; } }
        public float PremiumTimeMultiplier { get { return HasPhone ? 1.3f : 1f; } }
        public float NormalTimeMultiplier { get { return HasTablet ? 1.25f : 1f; } }
        public float EffectiveContrabandRisk { get { return ContrabandRisk * (HasDetector ? 0.5f : 1f); } }

        public float DeliveriesPerMinute
        {
            get
            {
                if (!Started) return 0f;
                float minutes = Mathf.Max(1f, (_gameplayTime - _shiftStartedAt) / 60f);
                return Delivered / minutes;
            }
        }

        public bool CanPlay
        {
            get { return Started && !IsGameOver && UI != null && !UI.IsBlocking; }
        }

        private readonly HashSet<string> _tutorials = new HashSet<string>();
        private readonly HashSet<int> _usedNumbers = new HashSet<int>();
        private readonly List<WarehouseSlot> _allSlots = new List<WarehouseSlot>();
        private float _nextNormalDelay;
        private float _nextPremiumDelay;
        private float _shopTutorialDeadline;
        private bool _premiumScheduleStarted;
        private float _radiationFxTimer;
        private float _heavyFxTimer;
        private float _shiftStartedAt;
        private float _gameplayTime;
        private Vector3 _lastIdlePosition;
        private float _idleSeconds;
        private bool _idleNoticeShown;
        private float _lastPremiumHitAt = -10f;
        private bool _packagesSpawned;
        private readonly HashSet<int> _damagedPremiumOrders = new HashSet<int>();
        private readonly HashSet<int> _finedPremiumOrders = new HashSet<int>();

        private class PendingSpawn
        {
            public WarehouseSlot Slot;
            public float At;
        }

        [System.Serializable]
        private class SaveData
        {
            public int version = 1;
            public int difficulty;
            public int money;
            public int delivered;
            public int errors;
            public float health;
            public float stamina;
            public float contrabandRisk;
            public float theftRiskBonus;
            public int pills;
            public int colleagueHires;
            public int colleaguePrice;
            public bool hasRohlja;
            public bool hasHazmat;
            public bool hasSneakers;
            public bool hasLadder;
            public bool hasVest;
            public bool hasCap;
            public bool hasDetector;
            public bool hasPhone;
            public bool hasTablet;
            public bool hasEnergy;
            public bool hasForklift;
            public bool hasJournal;
            public bool hasForkliftUpgrade;
            public bool hasKolyUpgrade;
            public bool kolyFired;
            public bool hernia;
            public bool scannerSystem;
            public bool scannerOwned;
            public bool autoScannerOwned;
            public bool pvzActive;
            public bool pvzCamera;
            public bool pvzFitting;
            public bool camerasActive;
            public bool slowWorkerWarning;
            public bool hardcoreEvent;
            public bool secondHardcoreEvent;
            public int hardcoreEventIndex;
            public int pvzDelivered;
        }

        public bool SuppressSave;
        public bool HasSave { get { return _saveData != null; } }
        private SaveData _saveData;
        private bool _isAutotest;
        private bool _loadingSave;
        private float _nextAutosave;

        private readonly List<PendingSpawn> _pendingSpawns = new List<PendingSpawn>();

        private void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 60;
            Application.runInBackground = true;
            _isAutotest = System.Array.Exists(System.Environment.GetCommandLineArgs(),
                arg => arg == "-autotest");
            if (!_isAutotest) LoadSaveFromDisk();
            Loc.Load();
            ModalTutorialsEnabled = PlayerPrefs.GetInt("gossnab_modal_tutorials", 1) == 1;
            BuildShopItems();
            BuildWorld();
            CreatePlayer();
            CreateAudio();
            BuildUI();
            UI.ShowMainMenu();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private string SavePath
        {
            get { return Path.Combine(Application.persistentDataPath, "gossnab_save.json"); }
        }

        private void LoadSaveFromDisk()
        {
            try
            {
                if (!File.Exists(SavePath)) return;
                string json = File.ReadAllText(SavePath);
                var data = JsonUtility.FromJson<SaveData>(json);
                if (data != null && data.version >= 1) _saveData = data;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("Gossnab: save load failed: " + e.Message);
            }
        }

        public void SaveGame()
        {
            if (_isAutotest || SuppressSave || _loadingSave || !Started || IsGameOver) return;
            try
            {
                var data = new SaveData
                {
                    difficulty = (int)CurrentDifficulty,
                    money = Money,
                    delivered = Delivered,
                    errors = Errors,
                    health = Health,
                    stamina = Stamina,
                    contrabandRisk = ContrabandRisk,
                    theftRiskBonus = TheftRiskBonus,
                    pills = Pills,
                    colleagueHires = ColleagueHires,
                    colleaguePrice = ColleaguePrice,
                    hasRohlja = HasRohlja,
                    hasHazmat = HasHazmat,
                    hasSneakers = HasSneakers,
                    hasLadder = HasLadder,
                    hasVest = HasVest,
                    hasCap = HasCap,
                    hasDetector = HasDetector,
                    hasPhone = HasPhone,
                    hasTablet = HasTablet,
                    hasEnergy = HasEnergyDrink,
                    hasForklift = HasForklift,
                    hasJournal = HasJournal,
                    hasForkliftUpgrade = HasForkliftUpgrade,
                    hasKolyUpgrade = HasKolyUpgrade,
                    kolyFired = KolyFired,
                    hernia = HerniaActive,
                    scannerSystem = ScannerSystemActive,
                    scannerOwned = ScannerOwned,
                    autoScannerOwned = AutoScannerOwned,
                    pvzActive = PvzActive,
                    pvzCamera = PvzCameraUpgrade,
                    pvzFitting = PvzFittingUpgrade,
                    camerasActive = CamerasActive,
                    slowWorkerWarning = SlowWorkerWarningShown,
                    hardcoreEvent = HardcoreEventTriggered,
                    secondHardcoreEvent = SecondHardcoreEventTriggered,
                    hardcoreEventIndex = HardcoreEventIndex,
                    pvzDelivered = PvzDelivered
                };
                _saveData = data;
                File.WriteAllText(SavePath, JsonUtility.ToJson(data, true));
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("Gossnab: save failed: " + e.Message);
            }
        }

        public void DeleteSave()
        {
            _saveData = null;
            try
            {
                if (File.Exists(SavePath)) File.Delete(SavePath);
            }
            catch (System.Exception)
            {
                // Ignore save deletion errors.
            }
        }

        public void ContinueSavedGame()
        {
            if (_saveData == null) return;
            var data = _saveData;
            CurrentDifficulty = (Difficulty)Mathf.Clamp(data.difficulty, 0, 2);
            if (UI != null) UI.ShowIntro();
            _loadingSave = true;
            BeginShift();
            _loadingSave = false;
            ApplySaveData(data);
            if (UI != null) UI.CloseIntro();
            SaveGame();
        }

        private void ApplySaveData(SaveData data)
        {
            Money = data.money;
            Delivered = data.delivered;
            Errors = data.errors;
            Health = data.health;
            ContrabandRisk = data.contrabandRisk;
            TheftRiskBonus = data.theftRiskBonus;
            Pills = data.pills;
            ColleagueHires = data.colleagueHires;
            ColleaguePrice = data.colleaguePrice;
            HasRohlja = data.hasRohlja;
            HasHazmat = data.hasHazmat;
            HasSneakers = data.hasSneakers;
            HasLadder = data.hasLadder;
            HasVest = data.hasVest;
            HasCap = data.hasCap;
            HasDetector = data.hasDetector;
            HasPhone = data.hasPhone;
            HasTablet = data.hasTablet;
            HasEnergyDrink = data.hasEnergy;
            HasForklift = data.hasForklift;
            HasJournal = data.hasJournal;
            HasForkliftUpgrade = data.hasForkliftUpgrade;
            HasKolyUpgrade = data.hasKolyUpgrade;
            KolyFired = data.kolyFired;
            HerniaActive = data.hernia;
            ScannerSystemActive = data.scannerSystem;
            ScannerOwned = data.scannerOwned;
            AutoScannerOwned = data.autoScannerOwned;
            PvzActive = data.pvzActive;
            PvzCameraUpgrade = data.pvzCamera;
            PvzFittingUpgrade = data.pvzFitting;
            CamerasActive = data.camerasActive;
            SlowWorkerWarningShown = data.slowWorkerWarning;
            HardcoreEventTriggered = data.hardcoreEvent;
            SecondHardcoreEventTriggered = data.secondHardcoreEvent;
            HardcoreEventIndex = data.hardcoreEventIndex;
            PvzDelivered = data.pvzDelivered;
            Stamina = Mathf.Clamp(data.stamina, 0f, StaminaMax);
            if (HardcoreEventIndex == 2) ApplyConfiscatedTechPrices();

            if (HasRohlja) SpawnEquipment(EquipmentType.Rohlja);
            if (HasForklift) SpawnEquipment(EquipmentType.Forklift);
            if (HasEnergyDrink) Stamina = Mathf.Clamp(data.stamina, 0f, StaminaMax);
            if (KolyFired && Colleague != null) Colleague.gameObject.SetActive(false);
            if (CamerasActive && World != null && World.SecurityCameras != null)
                World.SecurityCameras.SetActive(true);
            if (ScannerSystemActive)
            {
                AddShopItem(new ShopItemDef
                {
                    Id = "scanner", Name = "Кольцо-сканер", ShortName = "СК",
                    Description = "Нажмите ПКМ с посылкой в руках, чтобы отсканировать её перед лентой.",
                    Price = 600, OneTime = true, Accent = new Color(0.4f, 0.9f, 1f),
                    Kind = ShopItemKind.Equipment
                });
                if (ScannerOwned)
                {
                    AddShopItem(new ShopItemDef
                    {
                        Id = "autoscanner", Name = "Авто-кольцо", ShortName = "АСК",
                        Description = "Сканирует товар автоматически, когда вы берёте его в руки.",
                        Price = 6000, OneTime = true, Accent = new Color(1f, 0.45f, 0.55f),
                        Kind = ShopItemKind.Equipment
                    });
                }
            }
            if (HerniaActive)
            {
                AddShopItem(new ShopItemDef
                {
                    Id = "treatment", Name = "Отгул и лечение", ShortName = "ОТ",
                    Description = "Оформить отгул за 1500 ₽ и вылечить грыжу.",
                    Price = 1500, OneTime = true, Accent = new Color(0.55f, 1f, 0.85f),
                    Kind = ShopItemKind.Equipment
                });
            }
            if (PvzActive && World != null)
            {
                if (World.PvzRoot != null) World.PvzRoot.SetActive(true);
                if (World.PvzCustomer != null) World.PvzCustomer.SetActive(false);
                _nextPvzDelay = 2f;
                AddShopItem(new ShopItemDef
                {
                    Id = "pvz_camera", Name = "Камера наблюдения ПВЗ", ShortName = "КМ",
                    Description = "Повышает время ожидания клиента в ПВЗ на 20%.",
                    Price = 1200, OneTime = true, Accent = new Color(0.45f, 0.85f, 1f),
                    Kind = ShopItemKind.Equipment
                });
                AddShopItem(new ShopItemDef
                {
                    Id = "pvz_fitting", Name = "Примерочные ПВЗ", ShortName = "ПР",
                    Description = "Увеличивает интервал прихода клиентов ПВЗ на 10 секунд.",
                    Price = 1000, OneTime = true, Accent = new Color(0.85f, 0.7f, 1f),
                    Kind = ShopItemKind.Equipment
                });
            }
        }

        public void SetDifficulty(Difficulty difficulty)
        {
            if (!_isAutotest) DeleteSave();
            CurrentDifficulty = difficulty;
            ColleaguePrice = InitialColleaguePrice;
            ContrabandRisk = ContrabandStartRisk;
            Stamina = StaminaMax;
            ResetHardcoreState();
            ApplyDifficultyShopItems();
            if (World != null && World.SecurityCameras != null)
            {
                World.SecurityCameras.SetActive(false);
            }
        }

        private void ResetHardcoreState()
        {
            ScannerSystemActive = false;
            ScannerOwned = false;
            AutoScannerOwned = false;
            SealedRacksActive = false;
            SealedRacks.Clear();
            CountedRacks.Clear();
            _rackCountedPackages.Clear();
            SealCleanDeliveries = 0;
            SealCleanTarget = 10;
            HerniaActive = false;
            KolyFired = false;
            HasForkliftUpgrade = false;
            HasKolyUpgrade = false;
            HardcoreEventTriggered = false;
            SecondHardcoreEventTriggered = false;
            HardcoreEventIndex = -1;
            PvzActive = false;
            PvzOrder = null;
            PvzCameraUpgrade = false;
            PvzFittingUpgrade = false;
            PvzDelivered = 0;
            _nextPvzDelay = 0f;
            if (World != null && World.PvzRoot != null) World.PvzRoot.SetActive(false);
            if (World != null && World.PvzCustomer != null) World.PvzCustomer.SetActive(false);
            RemoveShopItem("pvz_camera");
            RemoveShopItem("pvz_fitting");
            RemoveShopItem("scanner");
            RemoveShopItem("autoscanner");
            RemoveShopItem("treatment");
            if (Colleague != null)
            {
                Colleague.gameObject.SetActive(true);
            }
        }

        private void ApplyDifficultyShopItems()
        {
            if (IsHardcore)
            {
                AddShopItem(new ShopItemDef
                {
                    Id = "forklift_upgrade",
                    Name = "Улучшение погрузчика",
                    ShortName = "ПГ+",
                    Description = "Ускоряет погрузчик до скорости выше бега игрока.",
                    Price = 3500,
                    OneTime = true,
                    Accent = new Color(1f, 0.55f, 0.22f),
                    Kind = ShopItemKind.Equipment
                });
                AddShopItem(new ShopItemDef
                {
                    Id = "koly_upgrade",
                    Name = "Апгрейд Коли",
                    ShortName = "КЛ+",
                    Description = "Коля начинает брать любые заказы, а цена его помощи уменьшается вдвое.",
                    Price = 400,
                    OneTime = true,
                    Accent = new Color(0.8f, 0.7f, 1f),
                    Kind = ShopItemKind.Equipment
                });
            }
            else
            {
                RemoveShopItem("forklift_upgrade");
                RemoveShopItem("koly_upgrade");
            }
        }

        private void AddShopItem(ShopItemDef item)
        {
            if (item == null) return;
            if (ShopItems.Exists(x => x.Id == item.Id)) return;
            ShopItems.Add(item);
        }

        private void RemoveShopItem(string id)
        {
            ShopItems.RemoveAll(x => x.Id == id);
        }

        public ShopItemDef FindShopItem(string id)
        {
            for (int i = 0; i < ShopItems.Count; i++)
            {
                if (ShopItems[i].Id == id) return ShopItems[i];
            }
            return null;
        }

        private void CreateAudio()
        {
            var audioGo = new GameObject("AUDIO");
            audioGo.transform.SetParent(transform);
            Audio = audioGo.AddComponent<AudioManager>();
            Audio.Initialize();
            Audio.StartSleepAmbience(Colleague.transform);
        }

        private void BuildWorld()
        {
            World = WarehouseBuilder.Build();
            Conveyor = World.Conveyor;
            Conveyor.SetCrossable(false);

            var root = new GameObject("PACKAGES").transform;
            root.SetParent(transform);
            PackageRoot = root;

            _allSlots.AddRange(World.Slots);

            var staticColleague = GameObject.Find("COLLEAGUE");
            Vector3 colleagueHome = new Vector3(-18.35f, 0f, -28.75f);
            Quaternion colleagueRotation = Quaternion.Euler(0f, 90f, 0f);
            if (staticColleague != null)
            {
                colleagueHome = staticColleague.transform.position;
                colleagueRotation = staticColleague.transform.rotation;
                foreach (Transform child in staticColleague.transform)
                {
                    if (!child.name.StartsWith("CHAIR")) child.gameObject.SetActive(false);
                }
            }
            var actorGo = new GameObject("COLLEAGUE_ACTOR");
            actorGo.transform.SetParent(transform);
            Colleague = actorGo.AddComponent<ColleagueActor>();
            Colleague.Setup(this, colleagueHome, colleagueRotation);
        }

        private void CreatePlayer()
        {
            var playerGo = new GameObject("PLAYER");
            playerGo.transform.position = World.PlayerStart;
            playerGo.transform.rotation = World.PlayerStartRotation.rotation;
            var cc = playerGo.AddComponent<CharacterController>();
            cc.height = 1.75f;
            cc.radius = 0.33f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.slopeLimit = 45f;
            cc.stepOffset = 0.28f;
            cc.skinWidth = 0.04f;
            Player = playerGo.AddComponent<PlayerController>();
            Player.Setup(this);
        }

        private void BuildUI()
        {
            var uiGo = new GameObject("GAME_UI");
            uiGo.transform.SetParent(transform);
            UI = uiGo.AddComponent<UIManager>();
            UI.Build(this);
        }

        private void BuildShopItems()
        {
            ShopItems.Clear();
            ShopItems.Add(new ShopItemDef
            {
                Id = "rohlja",
                Name = "Рохля",
                ShortName = "РХ",
                Description = "Физическая рохля у магазина. Берёт тяжёлые и крупногабаритные посылки. Управление на E.",
                Price = 2000,
                OneTime = true,
                Accent = new Color(0.35f, 0.75f, 1f),
                Kind = ShopItemKind.Equipment
            });
            ShopItems.Add(new ShopItemDef
            {
                Id = "forklift",
                Name = "Погрузчик",
                ShortName = "ПГ",
                Description = "Стоит у магазина. Садитесь на E и подъезжайте к посылке: E берёт любой груз. Скорость чуть ниже бега, выносливость не тратится.",
                Price = 5000,
                OneTime = true,
                Accent = new Color(1f, 0.72f, 0.2f),
                Kind = ShopItemKind.Equipment
            });
            ShopItems.Add(new ShopItemDef
            {
                Id = "journal",
                Name = "Журнал смены",
                ShortName = "ЖР",
                Description = "Справочник по значкам, процентам и услугам. Открывается на TAB.",
                Price = 100,
                OneTime = true,
                Accent = new Color(0.75f, 0.65f, 0.4f),
                Kind = ShopItemKind.Equipment
            });
            ShopItems.Add(new ShopItemDef
            {
                Id = "hazmat",
                Name = "ХБЗ",
                ShortName = "ХБ",
                Description = "Химическая защита. Радиоактивные посылки больше не отнимают здоровье при переноске.",
                Price = 1800,
                OneTime = true,
                Accent = new Color(0.5f, 0.95f, 0.4f),
                Kind = ShopItemKind.Equipment
            });
            ShopItems.Add(new ShopItemDef
            {
                Id = "sneakers",
                Name = "Кроссовки",
                ShortName = "КС",
                Description = "Shift — бег, Ctrl — присесть. Быстрое перемещение по складу.",
                Price = 1200,
                OneTime = true,
                Accent = new Color(0.35f, 0.9f, 0.8f),
                Kind = ShopItemKind.Equipment
            });
            ShopItems.Add(new ShopItemDef
            {
                Id = "pills",
                Name = "Таблетки",
                ShortName = "+",
                Description = "Восстанавливают 55 здоровья. Можно купить несколько. Использовать: H.",
                Price = 350,
                OneTime = false,
                Accent = new Color(1f, 0.45f, 0.5f),
                Kind = ShopItemKind.Consumable
            });
            ShopItems.Add(new ShopItemDef
            {
                Id = "energy",
                Name = "Энергетик",
                ShortName = "ЭН",
                Description = "Увеличивает максимальную выносливость на 100 и полностью восстанавливает её.",
                Price = 1800,
                OneTime = true,
                Accent = new Color(1f, 0.62f, 0.18f),
                Kind = ShopItemKind.Equipment
            });
            ShopItems.Add(new ShopItemDef
            {
                Id = "ladder",
                Name = "Лестница",
                ShortName = "ЛС",
                Description = "Лестница-мостик. После покупки лежит в инвентаре. Подойдите к ленте и нажмите E, чтобы поставить переход.",
                Price = 2000,
                OneTime = true,
                Accent = new Color(0.8f, 0.72f, 0.45f),
                Kind = ShopItemKind.Equipment
            });
            ShopItems.Add(new ShopItemDef
            {
                Id = "vest",
                Name = "Ветровка",
                ShortName = "ВТ",
                Description = "Лёгкая рабочая куртка. Увеличивает скорость передвижения на 10%.",
                Price = 1000,
                OneTime = true,
                Accent = new Color(0.35f, 0.65f, 1f),
                Kind = ShopItemKind.Equipment
            });
            ShopItems.Add(new ShopItemDef
            {
                Id = "cap",
                Name = "Кепка",
                ShortName = "КП",
                Description = "Снижает шанс разбить стекло или повредить хрупкий груз на 15%.",
                Price = 1100,
                OneTime = true,
                Accent = new Color(0.95f, 0.78f, 0.35f),
                Kind = ShopItemKind.Equipment
            });
            ShopItems.Add(new ShopItemDef
            {
                Id = "detector",
                Name = "Сломать детектор",
                ShortName = "ДТ",
                Description = "Один раз вмешаться в систему. Шанс обнаружить контрабанду на ленте снижается вдвое.",
                Price = 2000,
                OneTime = true,
                Accent = new Color(1f, 0.35f, 0.38f),
                Kind = ShopItemKind.Equipment
            });
            ShopItems.Add(new ShopItemDef
            {
                Id = "phone",
                Name = "Телефон",
                ShortName = "ТФ",
                Description = "Связь с диспетчером. Даёт +30% времени на премиум-заказ и премиум-клиента ПВЗ.",
                Price = 1200,
                OneTime = true,
                Accent = new Color(0.45f, 0.9f, 0.85f),
                Kind = ShopItemKind.Equipment
            });
            ShopItems.Add(new ShopItemDef
            {
                Id = "tablet",
                Name = "Планшет",
                ShortName = "ПЛ",
                Description = "Планшет с приложением склада. Позволяет узнать о заказе раньше, чем он появится, поэтому на основной заказ даётся на 25% больше времени.",
                Price = 900,
                OneTime = true,
                Accent = new Color(0.75f, 0.85f, 1f),
                Kind = ShopItemKind.Equipment
            });
        }

        public void BeginShift()
        {
            if (Started) return;
            Started = true;
            ResetHardcoreState();
            ApplyDifficultyShopItems();
            if (!_packagesSpawned)
            {
                _packagesSpawned = true;
                SpawnInitialPackages();
            }
            Stamina = StaminaMax;
            ContrabandRisk = ContrabandStartRisk;
            TheftRiskBonus = 0f;
            ColleaguePrice = InitialColleaguePrice;
            _shiftStartedAt = _gameplayTime;
            _lastIdlePosition = Player != null ? Player.transform.position : Vector3.zero;
            _idleSeconds = 0f;
            _idleNoticeShown = false;
            CamerasActive = false;
            SlowWorkerWarningShown = false;
            if (World != null && World.SecurityCameras != null)
            {
                World.SecurityCameras.SetActive(false);
            }
            PremiumDamageHits = 0;
            PremiumWarningShown = false;
            PremiumDoublePenalty = false;
            _damagedPremiumOrders.Clear();
            _finedPremiumOrders.Clear();
            if (Audio != null) Audio.PlayGameplayMusic();
            UI.CloseIntro();
            StartNormalOrder(true);
            UI.ShowHint("Найдите посылку по карточке справа.", 0f);
            SaveGame();
        }

        private void Update()
        {
            if (!Started || IsGameOver || UI == null) return;

            if (Time.time >= _nextAutosave)
            {
                _nextAutosave = Time.time + 20f;
                SaveGame();
            }

            if (UI.IsBlocking)
            {
                return;
            }

            _gameplayTime += Time.deltaTime;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.tabKey.wasPressedThisFrame)
                {
                    if (UI.ConsumedUiInputThisFrame) return;
                    if (!HasJournal)
                    {
                        UI.ShowToast("Журнал смены продаётся в магазине.", new Color(1f, 0.72f, 0.35f), 3f);
                        return;
                    }
                    UI.OpenJournal();
                    return;
                }
                if (kb.hKey.wasPressedThisFrame)
                {
                    UsePills();
                }
            }

            float dt = Time.deltaTime;
            TickOrders(dt);
            TickPvz(dt);
            TickPremiumSchedule(dt);
            ProcessPendingSpawns();
            TickLadderBridge(dt);
            TickWorkMonitors(dt);

            if (TutorialShopPending && _shopTutorialDeadline > 0f && _gameplayTime >= _shopTutorialDeadline)
            {
                TutorialShopPending = false;
                if (World.ShopMarker != null) World.ShopMarker.SetVisible(false);
                UI.ShowHint("Магазин всё ещё слева у входа. Следующий заказ ждёт на карточке.", 4f);
            }

            if (NormalOrder == null && !IsGameOver)
            {
                _nextNormalDelay -= dt;
                if (_nextNormalDelay <= 0f)
                {
                    StartNormalOrder(false);
                }
            }
        }

        private void TickWorkMonitors(float dt)
        {
            if (UI != null && UI.IsBlocking) return;
            if (Player == null) return;

            float shiftTime = _gameplayTime - _shiftStartedAt;
            if (CamerasEnabled && !SlowWorkerWarningShown && shiftTime >= 300f)
            {
                SlowWorkerWarningShown = true;
                float rate = DeliveriesPerMinute;
                if (rate <= 2f) TriggerSlowWorkerWarning();
            }

            if (!CamerasActive)
            {
                _lastIdlePosition = Player.transform.position;
                _idleSeconds = 0f;
                return;
            }

            Vector3 current = Player.transform.position;
            Vector3 a = current;
            Vector3 b = _lastIdlePosition;
            a.y = 0f;
            b.y = 0f;
            if (Vector3.Distance(a, b) > 0.04f)
            {
                _lastIdlePosition = current;
                _idleSeconds = 0f;
                return;
            }

            _idleSeconds += dt;
            while (_idleSeconds >= 1f)
            {
                _idleSeconds -= 1f;
                Money -= Mathf.RoundToInt(IdlePenaltyPerSecond);
                if (!_idleNoticeShown)
                {
                    _idleNoticeShown = true;
                    if (UI != null)
                    {
                        UI.ShowHint("Камеры зафиксировали простой: −" +
                                    Mathf.RoundToInt(IdlePenaltyPerSecond) + " ₽ за секунду.", 3.5f);
                    }
                }
            }
        }

        private void TriggerSlowWorkerWarning()
        {
            SlowWorkerWarningShown = true;
            CamerasActive = true;
            if (World != null && World.SecurityCameras != null)
            {
                World.SecurityCameras.SetActive(true);
            }
            if (UI != null)
            {
                UI.ShowEvent("КАМЕРЫ НА СКЛАДЕ",
                    "Через 5 минут смены начальник проверил темп: отправлено " +
                    Mathf.Max(0, Delivered) + " посылок — это меньше 2 в минуту. " +
                    "Он поставил по всему складу камеры и теперь следит за каждым шагом.\n\n" +
                    "Если стоите на месте, из зарплаты списывается " +
                    Mathf.RoundToInt(IdlePenaltyPerSecond) + " ₽ за каждую секунду простоя. " +
                    "Держите темп выше 2 посылок в минуту — камеры снимут. Если снова опуститесь до 2 или ниже, они вернутся.",
                    "Понятно", new Color(1f, 0.38f, 0.34f), "good_pace", "security_camera");
            }
        }

        private void EnableIdlePenaltySilently()
        {
            CamerasActive = true;
            if (World != null && World.SecurityCameras != null)
            {
                World.SecurityCameras.SetActive(true);
            }
            if (UI != null)
            {
                UI.ShowHint("Темп упал ниже 2 посылок в минуту: камеры снова включены.", 3f);
            }
        }

        private void DisableIdlePenalty()
        {
            if (!CamerasActive) return;
            CamerasActive = false;
            _idleSeconds = 0f;
            _idleNoticeShown = false;
            if (World != null && World.SecurityCameras != null)
            {
                World.SecurityCameras.SetActive(false);
            }
        }

        public void DrainStamina(float amount)
        {
            Stamina = Mathf.Max(0f, Stamina - Mathf.Max(0f, amount));
        }

        public void RegenStamina(float amount)
        {
            Stamina = Mathf.Min(StaminaMax, Stamina + Mathf.Max(0f, amount));
        }

        public bool IsRackAwaitingCount(string rackCode)
        {
            return SealedRacksActive && SealedRacks.Contains(rackCode) && !CountedRacks.Contains(rackCode);
        }

        public bool IsRackSealed(string rackCode)
        {
            return SealedRacksActive && SealedRacks.Contains(rackCode);
        }

        public void CountRackPackage(Package package)
        {
            if (package == null || !IsRackAwaitingCount(package.Info.RackCode)) return;
            string code = package.Info.RackCode;
            HashSet<int> counted;
            if (!_rackCountedPackages.TryGetValue(code, out counted))
            {
                counted = new HashSet<int>();
                _rackCountedPackages[code] = counted;
            }
            if (!counted.Add(package.Info.Number)) return;

            int total = 0;
            for (int i = 0; i < ActivePackages.Count; i++)
            {
                var p = ActivePackages[i];
                if (p == null || p.IsOnConveyor || p.Slot == null) continue;
                if (p.Info.RackCode == code) total++;
            }

            if (total > 0 && counted.Count >= total)
            {
                CountedRacks.Add(code);
                if (UI != null)
                {
                    UI.ShowToast("Стеллаж " + code + " пересчитан. Товар можно брать.",
                        new Color(0.45f, 1f, 0.65f), 3.5f);
                }
            }
            else if (UI != null)
            {
                UI.ShowToast("Пересчитано: " + counted.Count + " / " + total, new Color(0.65f, 0.85f, 1f), 2f);
            }
        }

        private void AfterDelivery()
        {
            if (SlowWorkerWarningShown)
            {
                if (DeliveriesPerMinute > 2f) DisableIdlePenalty();
                else if (!CamerasActive) EnableIdlePenaltySilently();
            }
            if (SealedRacksActive)
            {
                if (AreAllSealedRacksCounted() && Errors == _sealErrorsAtStart)
                {
                    SealCleanDeliveries++;
                }
                if (SealCleanDeliveries >= SealCleanTarget)
                {
                    UnsealRacks();
                }
            }
            TryTriggerHardcoreEvent();
            TryTriggerPvzEvent();
            SaveGame();
        }

        private bool AreAllSealedRacksCounted()
        {
            foreach (var code in SealedRacks)
            {
                if (!CountedRacks.Contains(code)) return false;
            }
            return true;
        }

        private void UnsealRacks()
        {
            if (!SealedRacksActive) return;
            SealedRacksActive = false;
            foreach (var code in SealedRacks)
            {
                WarehouseBuilder.SetRackSeal(code, false);
            }
            SealedRacks.Clear();
            CountedRacks.Clear();
            _rackCountedPackages.Clear();
            if (UI != null)
            {
                UI.ShowToast("Опечатанные стеллажи снова открыты.", new Color(0.45f, 1f, 0.65f), 4f);
            }
        }

        private void TickPvz(float dt)
        {
            if (UI != null && UI.IsBlocking) return;
            if (!PvzActive || IsGameOver) return;
            if (PvzOrder != null)
            {
                PvzOrder.TimeLeft -= dt;
                if (PvzOrder.TimeLeft <= 0f) TimeoutPvzOrder();
                return;
            }

            _nextPvzDelay -= dt;
            if (_nextPvzDelay <= 0f) StartPvzOrder();
        }

        private void StartPvzOrder()
        {
            if (!PvzActive || PvzOrder != null || IsGameOver) return;

            List<Package> normalCandidates = new List<Package>();
            List<Package> premiumCandidates = new List<Package>();
            var normalTarget = NormalOrder != null ? NormalOrder.Target : null;
            var premiumTarget = PremiumOrder != null ? PremiumOrder.Target : null;
            for (int i = 0; i < ActivePackages.Count; i++)
            {
                var p = ActivePackages[i];
                if (p == null || p.Slot == null || p.IsOnConveyor || p.OnEquipment) continue;
                if (p == normalTarget || p == premiumTarget || p == ColleagueTarget) continue;
                if (IsRackAwaitingCount(p.Info.RackCode)) continue;
                if (p.Info.Section == PackageSection.Premium) premiumCandidates.Add(p);
                else normalCandidates.Add(p);
            }

            bool premiumCustomer = premiumCandidates.Count > 0 && Random.value < 0.2f;
            var list = premiumCustomer ? premiumCandidates : normalCandidates;
            if (list.Count == 0) list = premiumCustomer ? normalCandidates : premiumCandidates;
            if (list.Count == 0)
            {
                _nextPvzDelay = 5f;
                return;
            }

            var target = list[Random.Range(0, list.Count)];
            premiumCustomer = target.Info.Section == PackageSection.Premium;
            float duration;
            if (premiumCustomer)
            {
                duration = PremiumOrderBase * PremiumTimeMultiplier * OrderTimeScale;
            }
            else
            {
                duration = 90f * (CurrentDifficulty == Difficulty.Hard && Delivered >= 90 ? 0.85f : 1f);
            }
            if (PvzCameraUpgrade) duration *= 1.2f;

            PvzOrder = new Order
            {
                Target = target,
                IsPremium = premiumCustomer,
                Duration = duration,
                TimeLeft = duration,
                StartedAt = Time.time,
                RewardBase = 500
            };
            if (World != null && World.PvzCustomer != null) World.PvzCustomer.SetActive(true);
            if (Audio != null) Audio.PlayPvzPackage(premiumCustomer);
            if (UI != null)
            {
                UI.ShowHint("ПВЗ: клиент ждёт заказ #" + target.Info.Number +
                            (premiumCustomer ? " (премиум)" : "") + ".", 5f);
            }
        }

        private void TimeoutPvzOrder()
        {
            if (PvzOrder == null) return;
            PvzOrder = null;
            _nextPvzDelay = PvzInterval();
            if (World != null && World.PvzCustomer != null) World.PvzCustomer.SetActive(false);
            AddMistake("Клиент ПВЗ не дождался заказа", 250);
        }

        public bool CompletePvzOrder(Package package)
        {
            if (PvzOrder == null || package == null || PvzOrder.Target != package) return false;

            if (package.Info.HasTrait(CargoTrait.Contraband) && Random.value < EffectiveContrabandRisk)
            {
                Lose("Клиент ПВЗ оказался проверяющим. Контрабанду нашли, вас уволили.");
                return false;
            }

            int reward = PvzOrder.IsPremium
                ? 480 + Mathf.RoundToInt(420f * PvzOrder.Progress01)
                : CalculateNormalReward(PvzOrder, package);
            Money += reward;
            PvzDelivered++;
            Delivered++;
            if (Audio != null) Audio.PlayDelivery();
            PvzOrder = null;
            _nextPvzDelay = PvzInterval();
            if (World != null && World.PvzCustomer != null) World.PvzCustomer.SetActive(false);
            RemovePackage(package, true);
            AfterDelivery();
            if (UI != null)
            {
                UI.ShowToast("ПВЗ: заказ выдан  +" + GossnabText.Money(reward),
                    new Color(0.55f, 1f, 0.8f), 4f);
            }
            if (Delivered >= TargetDeliveries) Win();
            return true;
        }

        private float PvzInterval()
        {
            return 25f + (PvzFittingUpgrade ? 10f : 0f);
        }

        private void TriggerPvzEvent()
        {
            PvzActive = true;
            if (World != null && World.PvzRoot != null) World.PvzRoot.SetActive(true);
            if (World != null && World.PvzCustomer != null) World.PvzCustomer.SetActive(false);
            _nextPvzDelay = 2f;
            AddShopItem(new ShopItemDef
            {
                Id = "pvz_camera",
                Name = "Камера наблюдения ПВЗ",
                ShortName = "КМ",
                Description = "Повышает время ожидания клиента в ПВЗ на 20%.",
                Price = 1200,
                OneTime = true,
                Accent = new Color(0.45f, 0.85f, 1f),
                Kind = ShopItemKind.Equipment
            });
            AddShopItem(new ShopItemDef
            {
                Id = "pvz_fitting",
                Name = "Примерочные ПВЗ",
                ShortName = "ПР",
                Description = "Увеличивает интервал прихода новых клиентов ПВЗ на 10 секунд.",
                Price = 1000,
                OneTime = true,
                Accent = new Color(0.85f, 0.7f, 1f),
                Kind = ShopItemKind.Equipment
            });
            if (UI != null)
            {
                UI.ShowEvent("ПВЗ ОТКРЫТ",
                    Loc.T("Начальник решил, что складу мало работы, и открыл на первом этаже ПВЗ.\n\n") +
                    Loc.T("Клиенты будут приходить за посылками. Найдите нужный товар на складе и отнесите его к прилавку ПВЗ — так же, как на ленту. У каждого клиента свой таймер на 1:30.\n\n") +
                    Loc.T("Оплата идёт отдельно от конвейера. Если выбросить заказ клиента в мусор, штраф гарантирован — кроме ценных товаров. Контрабанда в ПВЗ тоже может привести к увольнению."),
                    "Понятно", new Color(0.45f, 0.95f, 0.8f), "pvz", "shop_pvz_camera");
            }
        }

        private void TryTriggerHardcoreEvent()
        {
            if (!IsHardcore || HardcoreEventTriggered || IsGameOver) return;
            if (Delivered < 35 && Random.value >= 0.01f) return;

            HardcoreEventTriggered = true;
            HardcoreEventIndex = Random.Range(0, 5);
            switch (HardcoreEventIndex)
            {
                case 0:
                    TriggerScannerEvent();
                    break;
                case 1:
                    TriggerSealedRacksEvent();
                    break;
                case 2:
                    TriggerPhoneConfiscationEvent();
                    break;
                case 3:
                    TriggerHerniaEvent();
                    break;
                default:
                    TriggerKolyFiredEvent();
                    break;
            }
        }

        private void TryTriggerPvzEvent()
        {
            if (!IsHardcore || SecondHardcoreEventTriggered || IsGameOver) return;
            if (Delivered < 60) return;
            SecondHardcoreEventTriggered = true;
            TriggerPvzEvent();
        }

        private void TriggerScannerEvent()
        {
            ScannerSystemActive = true;
            AddShopItem(new ShopItemDef
            {
                Id = "scanner",
                Name = "Кольцо-сканер",
                ShortName = "СК",
                Description = "Нажмите ПКМ с посылкой в руках, чтобы отсканировать её перед лентой.",
                Price = 600,
                OneTime = true,
                Accent = new Color(0.4f, 0.9f, 1f),
                Kind = ShopItemKind.Equipment
            });
            if (UI != null)
            {
                UI.ShowEvent("СИСТЕМА СКАНИРОВАНИЯ",
                    Loc.T("Начальник вводит новую систему: перед отправкой товар нужно сканировать. Купите кольцо-сканер в магазине и нажимайте ПКМ с посылкой в руках.\n\n") +
                    Loc.T("Если положить неотсканированный товар на ленту, спишут половину его стоимости и засчитают ошибку.\n\n") +
                    Loc.T("После покупки кольца в магазине появится авто-кольцо за 6000 ₽ — оно сканирует товар само, когда вы берёте его в руки."),
                    "Понятно", new Color(0.4f, 0.9f, 1f), "", "shop_scanner");
            }
        }

        private void TriggerSealedRacksEvent()
        {
            SealedRacksActive = true;
            SealedRacks.Clear();
            CountedRacks.Clear();
            _rackCountedPackages.Clear();
            SealCleanDeliveries = 0;
            SealCleanTarget = 10;
            _sealErrorsAtStart = Errors;

            var codes = new List<string>();
            for (int i = 0; i < ActivePackages.Count; i++)
            {
                var p = ActivePackages[i];
                if (p == null || p.Slot == null) continue;
                if (!codes.Contains(p.Info.RackCode)) codes.Add(p.Info.RackCode);
            }
            for (int i = codes.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                var t = codes[i];
                codes[i] = codes[j];
                codes[j] = t;
            }
            int count = Mathf.Min(3, codes.Count);
            for (int i = 0; i < count; i++)
            {
                SealedRacks.Add(codes[i]);
                WarehouseBuilder.SetRackSeal(codes[i], true);
            }

            string list = string.Join(", ", codes.GetRange(0, count));
            if (UI != null)
            {
                UI.ShowEvent("ОПЕЧАТАННЫЕ СТЕЛЛАЖИ",
                    Loc.T("На складе пропадает товар. Начальник опечатал стеллажи: ") + list + ".\n\n" +
                    Loc.T("С них нельзя брать товар, пока вы не пересчитаете всё содержимое. Подойдите к каждому товару на этих стеллажах и нажмите ЛКМ, чтобы пересчитать его.\n\n") +
                    Loc.T("После пересчёта отработайте 10 товаров без ошибок и штрафов, чтобы снять печати. Если ошибётесь — хватит 5 чистых доставок. Из погрузчика пересчитывать нельзя."),
                    "Понятно", new Color(1f, 0.72f, 0.3f), "", "security_camera");
            }
        }

        private void TriggerPhoneConfiscationEvent()
        {
            bool hadPhone = HasPhone;
            bool hadTablet = HasTablet;
            HasPhone = false;
            HasTablet = false;
            ApplyConfiscatedTechPrices();
            if (UI != null)
            {
                string body = (hadPhone || hadTablet)
                    ? Loc.T("Начальнику не понравилась несанкционированная техника. Телефон и планшет конфискованы.\n\n") +
                      Loc.T("В магазине теперь продаются только корпоративные версии по 4500 ₽. Телефон снова даёт +30% времени на премиум-заказы, планшет — +25% времени на основной заказ. Купить их нужно заново.")
                    : Loc.T("Начальник заменил несанкционированную технику в магазине на корпоративную.\n\n") +
                      Loc.T("Корпоративный телефон стоит 4500 ₽ и даёт +30% времени на премиум-заказы. Корпоративный планшет тоже стоит 4500 ₽ и даёт +25% времени на основной заказ.");
                UI.ShowEvent("НЕСАНКЦИОННАЯ ТЕХНИКА", body,
                    "Понятно", new Color(1f, 0.45f, 0.35f), "warehouse", "shop_phone");
            }
        }

        private void ApplyConfiscatedTechPrices()
        {
            var phone = FindShopItem("phone");
            if (phone != null)
            {
                phone.Name = "Корпоративный телефон";
                phone.Description = "Санкционированная техника. Даёт +30% времени на премиум-заказ и премиум-клиента ПВЗ.";
                phone.Price = 4500;
            }
            var tablet = FindShopItem("tablet");
            if (tablet != null)
            {
                tablet.Name = "Корпоративный планшет";
                tablet.Description = "Санкционированная техника. Показывает заказ заранее и даёт +25% времени на основной заказ.";
                tablet.Price = 4500;
            }
        }

        private void TriggerHerniaEvent()
        {
            HerniaActive = true;
            Stamina = Mathf.Min(Stamina, StaminaMax);
            AddShopItem(new ShopItemDef
            {
                Id = "treatment",
                Name = "Отгул и лечение",
                ShortName = "ОТ",
                Description = "Оформить отгул и вылечить грыжу: вернуть скорость и стамину.",
                Price = 1500,
                OneTime = true,
                Accent = new Color(0.55f, 1f, 0.85f),
                Kind = ShopItemKind.Equipment
            });
            if (UI != null)
            {
                UI.ShowEvent("ГРЫЖА",
                    Loc.T("От тяжёлой работы у вас разболелась спина: скорость передвижения снижена на 25%, а максимальная стамина уменьшена вдвое.\n\n") +
                    Loc.T("Начальник не отпускает вас просто так. Накопите 1500 ₽ и оформите отгул в магазине, чтобы вылечиться."),
                    "Понятно", new Color(1f, 0.55f, 0.3f), "", "shop_treatment");
            }
        }

        private void TriggerKolyFiredEvent()
        {
            KolyFired = true;
            if (Colleague != null) Colleague.gameObject.SetActive(false);
            if (UI != null)
            {
                UI.ShowEvent("КОЛЮ УВОЛИЛИ",
                    "Начальник считает, что в штате слишком много сотрудников. Коля уволен навсегда: попросить его о помощи больше нельзя до конца смены.",
                    "Понятно", new Color(1f, 0.4f, 0.35f), "koly", "shop_colleague");
            }
        }

        public void HandlePremiumImpact(Package package, float impact)
        {
            if (IsGameOver || package == null || impact < 3.2f) return;
            if (package.Info.Trait != CargoTrait.Premium) return;
            bool premiumOrderTarget = PremiumOrder != null && PremiumOrder.Target == package;
            bool premiumPvzTarget = PvzOrder != null && PvzOrder.IsPremium && PvzOrder.Target == package;
            if (!premiumOrderTarget && !premiumPvzTarget) return;
            if (!BossComplaintsEnabled)
            {
                package.DamageFragileVisual();
                return;
            }
            if (Time.time - _lastPremiumHitAt < 1.2f) return;
            _lastPremiumHitAt = Time.time;

            package.DamageFragileVisual();
            int number = package.Info.Number;
            if (!_damagedPremiumOrders.Add(number)) return;

            if (_damagedPremiumOrders.Count == 1)
            {
                if (UI != null)
                {
                    UI.ShowToast("Осторожнее с премиум-грузами: товар помят.", new Color(1f, 0.72f, 0.32f), 4f);
                }
                return;
            }

            if (_damagedPremiumOrders.Count == 2 && !PremiumWarningShown)
            {
                PremiumWarningShown = true;
                PremiumDoublePenalty = true;
                PremiumDamageHits = _damagedPremiumOrders.Count;
                if (UI != null)
                {
                    UI.ShowEvent("ЖАЛОБА НА ПРЕМИУМ",
                        Loc.T("Вашему начальнику не нравится, как вы обращаетесь с премиум-товарами: на вас уже приходят жалобы. ") +
                        Loc.T("Теперь нужно быть в два раза аккуратнее.\n\n") +
                        Loc.T("За каждый следующий помятый премиум-заказ или премиум-заказ клиента ПВЗ с зарплаты будет списываться 1 000 ₽."),
                        "Понятно", new Color(1f, 0.55f, 0.25f), "trait_premium", "trait_premium");
                }
                return;
            }

            if (PremiumDoublePenalty && _finedPremiumOrders.Add(number))
            {
                const int fine = 1000;
                Money -= fine;
                PremiumDamageHits = _damagedPremiumOrders.Count;
                if (UI != null)
                {
                    UI.ShowToast("Помятый премиум: −1 000 ₽ (двойная оплата)", new Color(1f, 0.4f, 0.38f), 4f);
                }
                if (Audio != null) Audio.PlayPenalty();
                if (Player != null) Player.AddCameraShake(0.2f);
            }
        }

        private void TickOrders(float dt)
        {
            if (UI != null && UI.IsBlocking) return;
            if (NormalOrder != null)
            {
                NormalOrder.TimeLeft -= dt;
                if (NormalOrder.TimeLeft <= 0f)
                {
                    TimeoutNormalOrder();
                }
            }

            if (PremiumOrder != null)
            {
                bool premiumPaused = PvzOrder != null && PvzOrder.IsPremium;
                if (!premiumPaused) PremiumOrder.TimeLeft -= dt;
                if (PremiumOrder.TimeLeft <= 0f)
                {
                    TimeoutPremiumOrder();
                }
            }
        }

        private void TickPremiumSchedule(float dt)
        {
            if (UI != null && UI.IsBlocking) return;
            if (PremiumOrder != null || Delivered < 1 || TutorialShopPending) return;

            if (!_premiumScheduleStarted)
            {
                _premiumScheduleStarted = true;
                _nextPremiumDelay = Random.Range(26f, 42f) * PremiumDelayMultiplier;
            }

            _nextPremiumDelay -= dt;
            if (_nextPremiumDelay <= 0f)
            {
                TriggerPremiumOrder();
            }
        }

        private void StartNormalOrder(bool first)
        {
            if (IsGameOver) return;
            if (NormalOrder != null) return;

            List<Package> candidates = new List<Package>();
            for (int i = 0; i < ActivePackages.Count; i++)
            {
                var p = ActivePackages[i];
                if (p == null || p.Info == null || p.IsOnConveyor) continue;
                if (p.Info.Section == PackageSection.Premium) continue;
                if (p == ColleagueTarget) continue;
                if (PvzOrder != null && p == PvzOrder.Target) continue;
                candidates.Add(p);
            }
            if (candidates.Count == 0)
            {
                _nextNormalDelay = NextNormalOrderDelay();
                return;
            }

            Package selected = null;
            if (first)
            {
                for (int i = 0; i < candidates.Count; i++)
                {
                    if (candidates[i].Info.Section == PackageSection.Medium &&
                        candidates[i].Info.Trait == CargoTrait.Normal &&
                        !candidates[i].Info.HasSecondaryTrait)
                    {
                        selected = candidates[i];
                        break;
                    }
                }
            }
            if (selected == null)
            {
                selected = candidates[Random.Range(0, candidates.Count)];
            }

            var order = new Order
            {
                Target = selected,
                IsPremium = false,
                Duration = Mathf.Max(46f, NormalOrderBase - Delivered * 0.32f) * OrderTimeScale * NormalTimeMultiplier,
                TimeLeft = 0f,
                StartedAt = Time.time
            };
            order.TimeLeft = order.Duration;
            NormalOrder = order;
            if (Audio != null) Audio.PlayNewPackage(false);

            string hint = "Найдите посылку #" + selected.Info.Number + " на стеллаже " + selected.Info.RackCode + ".";
            if (first)
            {
                hint = "Найдите посылку по карточке справа.";
            }
            if (!TutorialShopPending)
            {
                UI.ShowHint(hint, first ? 0f : 6f);
            }

            if (selected.Info.HasTrait(CargoTrait.Contraband) && TutorialOnce("contraband"))
            {
                UI.ShowEvent("ОПАСНЫЙ ГРУЗ",
                    "В коробке может быть оружие или контрабанда. На ленте есть шанс, что груз заметят: тогда вас уволят.\n\nЕсли повезёт — оплата в 4 раза выше. Риск растёт после каждой удачной попытки. Не хотите рисковать — отнесите посылку в мусорный контейнер: денег за это не дадут.",
                    "Понятно", new Color(1f, 0.35f, 0.38f), "trait_contraband", "trait_contraband");
            }
        }

        private float NextPremiumDelay()
        {
            return Random.Range(48f, 80f) * PremiumDelayMultiplier;
        }

        private float NextNormalOrderDelay()
        {
            return Random.Range(1f, 5f);
        }

        private void TriggerPremiumOrder()
        {
            if (IsGameOver || PremiumOrder != null) return;
            if (PvzOrder != null && PvzOrder.IsPremium)
            {
                _nextPremiumDelay = 5f;
                return;
            }

            Package target = null;
            var premiumCandidates = new List<Package>();
            for (int i = 0; i < ActivePackages.Count; i++)
            {
                var p = ActivePackages[i];
                if (p != null && p.Info.Section == PackageSection.Premium && !p.IsOnConveyor &&
                    p != ColleagueTarget && !(PvzOrder != null && p == PvzOrder.Target))
                {
                    premiumCandidates.Add(p);
                }
            }
            if (premiumCandidates.Count > 0)
            {
                target = premiumCandidates[Random.Range(0, premiumCandidates.Count)];
            }
            if (target == null)
            {
                var slot = FindFreeSlot(PackageSection.Premium);
                if (slot == null) return;
                var info = CreateRandomInfo(slot);
                target = SpawnPackage(slot, info);
            }

            float duration = PremiumOrderBase * PremiumTimeMultiplier * OrderTimeScale;
            PremiumOrder = new Order
            {
                Target = target,
                IsPremium = true,
                Duration = duration,
                TimeLeft = duration,
                StartedAt = Time.time,
                RewardBase = 500
            };
            target.Info.IsPremiumTarget = true;
            _nextPremiumDelay = 9999f;
            if (Audio != null) Audio.PlayNewPackage(true);
            UI.ShowHint("ПРЕМИУМ-ЗАКАЗ! Золотая коробка ждёт на ленте. Основной таймер не остановлен.", 0f);
            if (TutorialOnce("premium"))
            {
                UI.ShowEvent("ПРЕМИУМ-ЗАКАЗ",
                    "Срочный заказ появился в премиум-зоне. Его таймер идёт отдельно, но основной заказ тоже продолжает тикать.\n\nУспеете доставить золотую посылку — получите крупную премию, опоздаете — штраф.\n\nТелефон в магазине добавляет 30% времени.",
                    "Понятно", new Color(1f, 0.78f, 0.28f), "trait_premium", "trait_premium");
            }
        }

        private void TimeoutNormalOrder()
        {
            if (NormalOrder == null) return;
            var target = NormalOrder.Target;
            NormalOrder = null;
            _nextNormalDelay = NextNormalOrderDelay();
            AddMistake("Заказ просрочен", 130);
            if (TutorialOnce("timeout"))
            {
                UI.ShowEvent("ВРЕМЯ ВЫШЛО",
                    "Заказ отменён. За слишком долгую доставку списали деньги и засчитали ошибку.\n\nСледите за таймером в правом нижнем углу. Скорость доставки влияет и на размер оплаты.",
                    "Понятно", new Color(1f, 0.55f, 0.35f), "trait_normal", "trait_normal");
            }
            if (target != null) target.SetHighlightOff();
            UI.ShowHint("Заказ просрочен. Ищем следующий товар...", 3f);
        }

        private void TimeoutPremiumOrder()
        {
            if (PremiumOrder == null) return;
            var target = PremiumOrder.Target;
            PremiumOrder = null;
            _nextPremiumDelay = NextPremiumDelay();
            AddMistake("Премиум-заказ опоздал", 380);
            if (target != null)
            {
                target.Info.IsPremiumTarget = false;
                RemovePackage(target, true);
            }
            if (TutorialOnce("premium_timeout"))
            {
                UI.ShowEvent("ПРЕМИУМ УПУЩЕН",
                    "Срочный заказ ушёл другому складу. За пропуск таймера начислен крупный штраф.\n\nВ следующий раз бросайте всё и бегите за золотой коробкой.",
                    "Понятно", new Color(1f, 0.4f, 0.4f), "trait_premium", "trait_premium");
            }
        }

        public void PlacePackageOnConveyor(Package package)
        {
            if (package == null || IsGameOver || package.IsOnConveyor) return;
            ApplyScanPenalty(package);
            if (IsGameOver) return;
            Vector3 beltPosition = Conveyor.GetPlacementPosition(package.transform.position, package.Size.y);
            package.transform.SetParent(PackageRoot, true);
            package.transform.position = beltPosition;
            package.transform.rotation = Quaternion.identity;
            var slot = package.Slot;
            ReleaseSlot(package);
            Conveyor.AcceptPackage(package);

            if (package.Info.HasTrait(CargoTrait.Contraband))
            {
                float risk = EffectiveContrabandRisk;
                if (Random.value < risk)
                {
                    Lose("Вас поймали на контрабанде. Смена окончена, вещи изъяты.");
                    return;
                }
                ContrabandRisk = Mathf.Min(0.42f, ContrabandRisk + 0.04f);
                UI.ShowToast("Пронесло! Контрабанда не найдена. Риск вырос.", new Color(1f, 0.55f, 0.5f), 4f);
            }

            if (PremiumOrder != null && PremiumOrder.Target != null &&
                (package == PremiumOrder.Target || package.Info.Number == PremiumOrder.Target.Info.Number))
            {
                CompletePremiumOrder(package);
                return;
            }

            if (NormalOrder != null && NormalOrder.Target != null &&
                (package == NormalOrder.Target || package.Info.Number == NormalOrder.Target.Info.Number))
            {
                CompleteNormalOrder(package);
                return;
            }

            if (PvzOrder != null && PvzOrder.Target != null &&
                (package == PvzOrder.Target || package.Info.Number == PvzOrder.Target.Info.Number))
            {
                // The customer's order went onto the belt: the customer leaves and
                // only one mistake is counted, with no payout for this package.
                PvzOrder = null;
                _nextPvzDelay = PvzInterval();
                if (World != null && World.PvzCustomer != null) World.PvzCustomer.SetActive(false);
                AddMistake("Заказ клиента ПВЗ ушёл на ленту", 0);
                return;
            }

            // Wrong item.
            AddMistake("Не та посылка", 120);
            if (TutorialOnce("wrong_package"))
            {
                UI.ShowEvent("НЕ ТА ПОСЫЛКА",
                    "На ленту ушёл не тот товар. Заказ не выполнен, начислен штраф и ошибка.\n\nПеред отправкой сверяйте номер, стеллаж и значки в карточке справа.",
                    "Понятно", new Color(1f, 0.55f, 0.25f), "trait_normal", "trait_normal");
            }
        }

        private void CompleteNormalOrder(Package package)
        {
            var order = NormalOrder;
            NormalOrder = null;
            _nextNormalDelay = NextNormalOrderDelay();

            int reward = CalculateNormalReward(order, package);
            Money += reward;
            Delivered++;
            if (Audio != null) Audio.PlayDelivery();
            AfterDelivery();

            string suffix = package.Info.Damaged ? "  (товар помят)" : "";
            UI.ShowToast("+" + GossnabText.Money(reward) + suffix, new Color(0.4f, 1f, 0.6f), 3f);
            UI.ShowHint("Посылка отправлена. Следующий заказ уже готовится.", 3f);

            if (Delivered == 1)
            {
                TutorialShopPending = true;
                _shopTutorialDeadline = _gameplayTime + 60f;
                if (World.ShopMarker != null) World.ShopMarker.SetVisible(true);
                UI.ShowHint("Первая доставка оплачена! Загляните в магазин — на зарплату можно купить снаряжение.", 0f);
            }

            if (Delivered >= TargetDeliveries)
            {
                Win();
                return;
            }

            if (TutorialShopPending) if (World.ShopMarker != null) World.ShopMarker.SetVisible(true);
        }

        private void CompletePremiumOrder(Package package)
        {
            var order = PremiumOrder;
            PremiumOrder = null;
            _nextPremiumDelay = NextPremiumDelay();

            int reward = 480 + Mathf.RoundToInt(420f * order.Progress01);
            Money += reward;
            Delivered++;
            if (Audio != null) Audio.PlayDelivery();
            AfterDelivery();

            package.Info.IsPremiumTarget = false;
            package.SetHighlightOff();
            UI.ShowToast("ПРЕМИУМ ДОСТАВЛЕН  +" + GossnabText.Money(reward), new Color(1f, 0.82f, 0.3f), 4f);
            UI.ShowHint("Премиум доставлен. Возвращаемся к обычному заказу.", 4f);

            if (Delivered >= TargetDeliveries)
            {
                Win();
            }
        }

        public int EstimateReward(Order order)
        {
            if (order == null || order.Target == null) return 0;
            if (order.IsPremium)
            {
                return 480 + Mathf.RoundToInt(420f * order.Progress01);
            }
            return CalculateNormalReward(order, order.Target);
        }

        private int CalculateNormalReward(Order order, Package package)
        {
            int sectionBase;
            switch (package.Info.Section)
            {
                case PackageSection.Oversized: sectionBase = 170; break;
                case PackageSection.Small: sectionBase = 100; break;
                default: sectionBase = 135; break;
            }
            float speed01 = order == null ? 0f : order.Progress01;
            int reward = sectionBase + Mathf.RoundToInt(180f * speed01);
            if (package.Info.Damaged) reward = Mathf.RoundToInt(reward * 0.55f);
            if (package.Info.HasTrait(CargoTrait.Contraband)) reward *= 4;
            return Mathf.Max(20, reward);
        }

        public void OnPackagePicked(Package package)
        {
            if (package == null) return;
            if (ScannerSystemActive && AutoScannerOwned) package.MarkScanned();
            if (package == (NormalOrder != null ? NormalOrder.Target : null) ||
                package == (PremiumOrder != null ? PremiumOrder.Target : null))
            {
                UI.ShowHint("Несите посылку к ленте.", 5f);
            }

            if (package.Info.HasTrait(CargoTrait.Heavy) && TutorialOnce("heavy"))
            {
                UI.ShowEvent("ТЯЖЁЛАЯ ПОСЫЛКА",
                    "Тяжёлый груз замедляет. Каждую секунду есть 5% шанс надорвать спину и потерять 40 здоровья.\n\nРохля для тяжёлых посылок или сонный Коля из магазина помогут донести заказ без риска.",
                    "Понятно", new Color(1f, 0.66f, 0.28f), "trait_heavy", "trait_heavy");
            }
            else if (package.Info.HasTrait(CargoTrait.Valuable) && TutorialOnce("valuable"))
            {
                UI.ShowEvent("ЦЕННАЯ ПОСЫЛКА",
                    "Внутри ценные вещи. Их можно отправить по заказу или выбросить посылку в мусор и забрать содержимое — оно дороже оплаты за доставку.\n\nНо есть 5% шанс, что за потерянный заказ выпишут штраф. Решайте, что важнее: спокойная доставка или быстрая нажива.",
                    "Понятно", new Color(0.45f, 1f, 0.78f), "trait_valuable", "trait_valuable");
            }
            else if (package.Info.HasTrait(CargoTrait.Radioactive) && TutorialOnce("radio"))
            {
                UI.ShowEvent("РАДИОАКТИВНАЯ ПОСЫЛКА",
                    "Посылка фонит. Пока вы её несёте, здоровье падает.\n\nКупите ХБЗ в магазине — с химической защитой переноска безопасна.",
                    "Понятно", new Color(0.6f, 1f, 0.35f), "trait_radioactive", "trait_radioactive");
            }
            else if (package.Info.HasTrait(CargoTrait.Contraband) && TutorialOnce("contraband"))
            {
                UI.ShowEvent("ОПАСНЫЙ ГРУЗ",
                    "В коробке может быть оружие или контрабанда. На ленте есть шанс, что груз заметят: тогда вас уволят.\n\nЕсли повезёт — оплата в 4 раза выше. Риск растёт после каждой удачной попытки. Не хотите рисковать — отнесите посылку в мусорный контейнер: денег за это не дадут.",
                    "Понятно", new Color(1f, 0.35f, 0.38f), "trait_contraband", "trait_contraband");
            }
            else if (package.Info.HasTrait(CargoTrait.Glass) && TutorialOnce("glass_pickup"))
            {
                UI.ShowHint("Стекло. Не бросайте и не бейте о стены — ущерб вычтут из зарплаты.", 5f);
            }
        }

        public void HandleGlassBroken(Package package)
        {
            if (package == null || package.IsBroken || IsGameOver) return;
            package.MarkBroken();
            bool wasTarget = (NormalOrder != null && package == NormalOrder.Target) ||
                             (PremiumOrder != null && package == PremiumOrder.Target);

            ReleaseSlot(package);
            RemovePackage(package, true);
            if (wasTarget)
            {
                if (NormalOrder != null && NormalOrder.Target == package)
                {
                    NormalOrder = null;
                    _nextNormalDelay = NextNormalOrderDelay();
                }
                if (PremiumOrder != null && PremiumOrder.Target == package)
                {
                    PremiumOrder = null;
                    _nextPremiumDelay = NextPremiumDelay();
                }
            }

            if (Audio != null) Audio.PlayGlassBreak();
            AddMistake("Разбито стекло", 340);
            if (TutorialOnce("glass_broken"))
            {
                UI.ShowEvent("СТЕКЛО РАЗБИЛОСЬ",
                    "Товар разбился при ударе. Стоимость ущерба вычли из зарплаты, а ошибка засчитана.\n\nСтекло нельзя бросать и бить о стены. Кепка из магазина снижает шанс разбить хрупкий груз.",
                    "Понятно", new Color(0.5f, 0.85f, 1f), "trait_glass", "trait_glass");
            }
        }

        public void HandleFragileDamaged(Package package)
        {
            if (package == null || IsGameOver) return;
            package.DamageFragileVisual();
            if (TutorialOnce("fragile_broken"))
            {
                UI.ShowEvent("ХРУПКИЙ ГРУЗ ПОМЯТ",
                    "Посылка повреждена при падении. Штрафа нет, но её стоимость снизилась — за доставку заплатят меньше.\n\nКепка уменьшает шанс повредить хрупкий товар.",
                    "Понятно", new Color(1f, 0.75f, 0.35f), "trait_fragile", "trait_fragile");
            }
            else
            {
                UI.ShowToast("Хрупкий груз помят — стоимость снижена", new Color(1f, 0.72f, 0.3f), 3f);
            }
        }

        public bool NeedsScan(Package package)
        {
            return ScannerSystemActive && package != null && !package.IsScanned;
        }

        public bool IsScannerTarget(Package package)
        {
            if (package == null) return false;
            return (NormalOrder != null && NormalOrder.Target == package) ||
                   (PremiumOrder != null && PremiumOrder.Target == package) ||
                   (PvzOrder != null && PvzOrder.Target == package);
        }

        public void ScanPackage(Package package)
        {
            if (package == null || !ScannerSystemActive || package.IsScanned) return;
            if (!ScannerOwned && !AutoScannerOwned) return;
            if (!IsScannerTarget(package))
            {
                if (Audio != null) Audio.PlayPenalty();
                if (UI != null)
                {
                    UI.ShowToast("Неверная посылка. Сканируйте товар из активного заказа.",
                        new Color(1f, 0.4f, 0.38f), 3f);
                }
                return;
            }
            package.MarkScanned();
            if (Audio != null) Audio.PlayScan();
            if (UI != null) UI.ShowToast("Товар отсканирован", new Color(0.4f, 0.95f, 1f), 2f);
        }

        private int EstimatePackageValue(Package package)
        {
            if (package == null) return 0;
            if (package.Info.HasTrait(CargoTrait.Valuable))
            {
                return Mathf.Max(650, package.Info.ValuableReward);
            }
            int sectionBonus = package.Info.Section == PackageSection.Oversized ? 120 :
                package.Info.Section == PackageSection.Medium ? 60 :
                package.Info.Section == PackageSection.Small ? 20 : 0;
            return Mathf.RoundToInt(80f + package.Info.Weight * 7f + sectionBonus);
        }

        private void ApplyScanPenalty(Package package)
        {
            if (!NeedsScan(package)) return;
            int penalty = Mathf.RoundToInt(EstimatePackageValue(package) * 0.5f);
            AddMistake("Товар не отсканирован", penalty);
            if (UI != null)
            {
                UI.ShowHint("Товар был не отсканирован: списан штраф и засчитана ошибка.", 4f);
            }
        }

        public bool DisposePackage(Package package)
        {
            if (package == null) return false;
            if (PremiumOrder != null && package == PremiumOrder.Target)
            {
                UI.ShowToast("Премиум-заказ нельзя выбрасывать", new Color(1f, 0.5f, 0.4f));
                return false;
            }

            if (PvzOrder != null && package == PvzOrder.Target)
            {
                bool pvzValuable = package.Info.HasTrait(CargoTrait.Valuable);
                bool pvzContraband = package.Info.HasTrait(CargoTrait.Contraband);
                PvzOrder = null;
                _nextPvzDelay = PvzInterval();
                if (World != null && World.PvzCustomer != null) World.PvzCustomer.SetActive(false);
                if (pvzContraband)
                {
                    if (Audio != null) Audio.PlayShopBuy();
                    UI.ShowToast("Контрабанда утилизирована. Денег за это не дают.",
                        new Color(0.8f, 0.86f, 0.62f), 4f);
                    ReleaseSlot(package);
                    RemovePackage(package, true);
                    return true;
                }
                if (!pvzValuable)
                {
                    AddMistake("Заказ клиента ПВЗ выброшен", 500);
                    ReleaseSlot(package);
                    RemovePackage(package, true);
                    return true;
                }
            }

            bool wasTarget = NormalOrder != null && package == NormalOrder.Target;
            bool valuable = package.Info.HasTrait(CargoTrait.Valuable);
            if (wasTarget)
            {
                NormalOrder = null;
                _nextNormalDelay = NextNormalOrderDelay();
                UI.ShowHint("Заказ утилизирован. Скоро поступит новый.", 4f);
            }

            if (package.Info.HasTrait(CargoTrait.Contraband))
            {
                if (Audio != null) Audio.PlayShopBuy();
                UI.ShowToast("Контрабанда утилизирована. Денег за это не дают.",
                    new Color(0.8f, 0.86f, 0.62f), 4f);
                ReleaseSlot(package);
                RemovePackage(package, true);
                return true;
            }

            int sectionBonus = package.Info.Section == PackageSection.Oversized ? 120 :
                package.Info.Section == PackageSection.Medium ? 60 :
                package.Info.Section == PackageSection.Small ? 20 : 0;
            int reward = valuable
                ? Mathf.Max(650, package.Info.ValuableReward)
                : Mathf.RoundToInt(80f + package.Info.Weight * 7f + sectionBonus);
            Money += reward;

            float risk = (valuable ? ValuableTheftChance : RegularTheftChance) + TheftRiskBonus;
            TheftRiskBonus = Mathf.Min(0.45f, TheftRiskBonus + TheftRiskStep);
            bool caught = Random.value < risk;
            if (caught)
            {
                Money -= reward;
                AddMistake("Кражу заметили на камерах", 500);
            }
            else
            {
                string message = (valuable ? "Ценности из посылки" : "Содержимое посылки") +
                                 ": +" + GossnabText.Money(reward);
                if (Audio != null) Audio.PlayShopBuy();
                UI.ShowToast(message, new Color(0.45f, 1f, 0.78f), 4f);
            }

            ReleaseSlot(package);
            RemovePackage(package, true);
            return true;
        }

        public void ApplyRadiation(float dt)
        {
            if (!Started || IsGameOver || HasHazmat) return;
            Health = Mathf.Max(0f, Health - 4.2f * dt);
            _radiationFxTimer -= dt;
            if (_radiationFxTimer <= 0f)
            {
                _radiationFxTimer = 0.55f;
                if (UI != null) UI.FlashDamage(0.32f);
                if (Player != null) Player.AddCameraShake(0.13f);
            }
            if (Health <= 0f)
            {
                Lose("Радиация подорвала здоровье. Вас уволили.");
            }
        }

        public void ApplyHeavyBackInjury()
        {
            if (!Started || IsGameOver) return;
            Health = Mathf.Max(0f, Health - HeavyInjuryDamage);
            if (UI != null)
            {
                UI.FlashDamage(0.72f);
                UI.ShowToast("Спина надорвана!  −" + Mathf.RoundToInt(HeavyInjuryDamage) + " здоровья",
                    new Color(1f, 0.42f, 0.35f), 4.5f);
            }
            if (Player != null) Player.AddCameraShake(0.45f);
            if (Audio != null) Audio.PlayPenalty();
            if (Health <= 0f)
            {
                Lose("Спина не выдержала тяжёлой работы. Вас уволили.");
            }
        }

        public void ApplyHeavyStrain(float dt)
        {
            if (!Started || IsGameOver) return;
            Health = Mathf.Max(0f, Health - 1.15f * dt);
            _heavyFxTimer -= dt;
            if (_heavyFxTimer <= 0f)
            {
                _heavyFxTimer = 1.4f;
                if (UI != null) UI.FlashDamage(0.14f);
                if (Player != null) Player.AddCameraShake(0.08f);
            }
            if (Health <= 0f)
            {
                Lose("Спина не выдержала тяжёлой работы. Вас уволили.");
            }
        }

        public void AddMistake(string reason, int fine)
        {
            if (IsGameOver) return;
            if (Audio != null) Audio.PlayPenalty();
            if (UI != null) UI.FlashDamage(0.42f);
            if (Player != null) Player.AddCameraShake(0.3f);
            Errors++;
            if (SealedRacksActive)
            {
                SealCleanTarget = 5;
                SealCleanDeliveries = 0;
                _sealErrorsAtStart = Errors;
            }
            fine = Mathf.RoundToInt(fine * FineMultiplier);
            if (fine > 0)
            {
                Money -= fine;
                UI.ShowToast(reason + "  −" + GossnabText.Money(fine), new Color(1f, 0.38f, 0.38f), 4f);
            }
            else
            {
                UI.ShowToast(reason, new Color(1f, 0.38f, 0.38f), 3f);
            }

            if (Errors >= MaxErrors)
            {
                Lose("Допущено слишком много ошибок. Вас уволили.");
            }
        }

        private void Lose(string reason)
        {
            if (IsGameOver) return;
            DeleteSave();
            IsGameOver = true;
            Won = false;
            if (Player != null && Player.CarriedPackage != null)
            {
                var carried = Player.CarriedPackage;
                carried.Release(Vector3.zero, false);
            }
            HasRohlja = false;
            HasHazmat = false;
            HasCart = false;
            HasSneakers = false;
            HasLadder = false;
            DeployedLadder = null;
            _ladderOffGrace = 0f;
            HasVest = false;
            HasCap = false;
            HasDetector = false;
            HasPhone = false;
            Pills = 0;
            Conveyor.SetCrossable(false);
            for (int i = 0; i < EquipmentObjects.Count; i++)
            {
                if (EquipmentObjects[i] != null) Destroy(EquipmentObjects[i].gameObject);
            }
            EquipmentObjects.Clear();
            if (World.ShopMarker != null) World.ShopMarker.SetVisible(false);
            if (Audio != null) Audio.PlayLoseMusic();
            UI.ShowEnd(false, Loc.T("ВАС УВОЛИЛИ"),
                Loc.T(reason) + "\n\n" + Loc.T("Рабочий инвентарь изъят. Смена окончена."));
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Win()
        {
            if (IsGameOver) return;
            DeleteSave();
            IsGameOver = true;
            Won = true;
            if (Audio != null) Audio.PlayWinMusic();
            UI.ShowEnd(true, Loc.T("БОСС СКЛАДА"),
                TargetDeliveries + " " +
                Loc.T("посылок отправлены. Вы выжили на этой смене и стали боссом склада Ozan.\n\nТеперь конвейер работает на вас."));
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void UsePills()
        {
            if (Pills <= 0)
            {
                UI.ShowToast("Таблеток нет. Купите в магазине.", new Color(1f, 0.6f, 0.5f));
                return;
            }
            if (Health >= 100f)
            {
                UI.ShowToast("Здоровье уже полное", new Color(0.7f, 0.9f, 0.8f));
                return;
            }
            Pills--;
            Health = Mathf.Min(100f, Health + 55f);
            UI.ShowToast("Таблетки приняты  +55 здоровья", new Color(0.5f, 1f, 0.6f));
        }

        public void OpenShop()
        {
            if (IsGameOver) return;
            if (Audio != null) Audio.PlayShopOpen();
            if (TutorialShopPending)
            {
                TutorialShopPending = false;
                _shopTutorialDeadline = 0f;
                if (World.ShopMarker != null) World.ShopMarker.SetVisible(false);
                UI.ShowHint("", 0f);
            }
            UI.OpenShop();
        }

        public bool IsOwned(string id)
        {
            switch (id)
            {
                case "rohlja": return HasRohlja;
                case "forklift": return HasForklift;
                case "forklift_upgrade": return HasForkliftUpgrade;
                case "koly_upgrade": return HasKolyUpgrade;
                case "journal": return HasJournal;
                case "scanner": return ScannerOwned;
                case "autoscanner": return AutoScannerOwned;
                case "treatment": return !HerniaActive;
                case "pvz_camera": return PvzCameraUpgrade;
                case "pvz_fitting": return PvzFittingUpgrade;
                case "energy": return HasEnergyDrink;
                case "hazmat": return HasHazmat;
                case "cart": return HasCart;
                case "sneakers": return HasSneakers;
                case "ladder": return HasLadder;
                case "vest": return HasVest;
                case "cap": return HasCap;
                case "detector": return HasDetector;
                case "phone": return HasPhone;
                case "tablet": return HasTablet;
                default: return false;
            }
        }

        public int GetPrice(ShopItemDef item)
        {
            if (item.Id == "forklift") return ForkliftPrice;
            if (item.Id == "scanner" || item.Id == "autoscanner" ||
                item.Id == "treatment" || item.Id == "forklift_upgrade" ||
                item.Id == "koly_upgrade" || item.Id == "pvz_camera" ||
                item.Id == "pvz_fitting")
            {
                return item.Price;
            }
            if ((item.Id == "phone" || item.Id == "tablet") && item.Price >= 4500) return item.Price;
            if (CurrentDifficulty == Difficulty.Hard)
            {
                return Mathf.RoundToInt(item.Price * ShopPriceMultiplier);
            }
            return item.Price;
        }

        public bool PurchaseItem(string id)
        {
            if (IsGameOver) return false;
            ShopItemDef item = ShopItems.Find(x => x.Id == id);
            if (item == null) return false;
            if (item.OneTime && IsOwned(id))
            {
                UI.ShowToast("Уже куплено", new Color(0.75f, 0.85f, 0.95f));
                return false;
            }

            int price = GetPrice(item);
            if (Money < price)
            {
                UI.ShowToast("Недостаточно денег", new Color(1f, 0.45f, 0.42f));
                return false;
            }

            Money -= price;
            switch (id)
            {
                case "rohlja":
                    HasRohlja = true;
                    SpawnEquipment(EquipmentType.Rohlja);
                    break;
                case "forklift":
                    HasForklift = true;
                    SpawnEquipment(EquipmentType.Forklift);
                    break;
                case "energy":
                    HasEnergyDrink = true;
                    Stamina = StaminaMax;
                    break;
                case "forklift_upgrade":
                    HasForkliftUpgrade = true;
                    break;
                case "koly_upgrade":
                    HasKolyUpgrade = true;
                    ColleaguePrice = Mathf.Max(50, ColleaguePrice / 2);
                    break;
                case "journal":
                    HasJournal = true;
                    break;
                case "scanner":
                    ScannerOwned = true;
                    AddShopItem(new ShopItemDef
                    {
                        Id = "autoscanner",
                        Name = "Авто-кольцо",
                        ShortName = "АСК",
                        Description = "Пикает и сканирует товар автоматически, когда вы берёте его в руки.",
                        Price = 6000,
                        OneTime = true,
                        Accent = new Color(1f, 0.45f, 0.55f),
                        Kind = ShopItemKind.Equipment
                    });
                    break;
                case "autoscanner":
                    AutoScannerOwned = true;
                    break;
                case "treatment":
                    HerniaActive = false;
                    Stamina = StaminaMax;
                    break;
                case "pvz_camera":
                    PvzCameraUpgrade = true;
                    if (PvzOrder != null)
                    {
                        PvzOrder.Duration *= 1.2f;
                        PvzOrder.TimeLeft *= 1.2f;
                    }
                    break;
                case "pvz_fitting":
                    PvzFittingUpgrade = true;
                    _nextPvzDelay += 10f;
                    break;
                case "hazmat":
                    HasHazmat = true;
                    break;
                case "sneakers":
                    HasSneakers = true;
                    break;
                case "pills":
                    Pills++;
                    break;
                case "ladder":
                    HasLadder = true;
                    break;
                case "vest":
                    HasVest = true;
                    break;
                case "cap":
                    HasCap = true;
                    break;
                case "detector":
                    HasDetector = true;
                    break;
                case "phone":
                    HasPhone = true;
                    if (PremiumOrder != null)
                    {
                        PremiumOrder.Duration *= 1.3f;
                        PremiumOrder.TimeLeft *= 1.3f;
                    }
                    if (PvzOrder != null && PvzOrder.IsPremium)
                    {
                        PvzOrder.Duration *= 1.3f;
                        PvzOrder.TimeLeft *= 1.3f;
                    }
                    break;
                case "tablet":
                    HasTablet = true;
                    if (NormalOrder != null)
                    {
                        NormalOrder.Duration *= 1.25f;
                        NormalOrder.TimeLeft *= 1.25f;
                    }
                    break;
            }

            SaveGame();
            if (Audio != null) Audio.PlayShopBuy();
            return true;
        }

        public bool GetShopDetails(string id, out string title, out string body,
            out string imageKey, out string iconKey, out Color accent)
        {
            title = "";
            body = "";
            imageKey = "";
            iconKey = "";
            accent = Color.white;
            var current = FindShopItem(id);
            if (current != null && current.Name.StartsWith("Корпоративный"))
            {
                title = current.Name.ToUpperInvariant();
                body = current.Description;
                iconKey = IconFactory.ShopKey(id);
                accent = current.Accent;
                return true;
            }
            switch (id)
            {
                case "forklift_upgrade":
                    title = "УЛУЧШЕНИЕ ПОГРУЗЧИКА";
                    body = "Двигатель и привод форсированы. Погрузчик теперь быстрее бега игрока.";
                    imageKey = "forklift";
                    iconKey = "shop_forklift_upgrade";
                    accent = new Color(1f, 0.55f, 0.22f);
                    break;
                case "koly_upgrade":
                    title = "АПГРЕЙД КОЛИ";
                    body = "Коля теперь берёт любые заказы, а цена его помощи уменьшена вдвое.";
                    imageKey = "warehouse";
                    iconKey = "shop_koly_upgrade";
                    accent = new Color(0.8f, 0.7f, 1f);
                    break;
                case "journal":
                    title = "ЖУРНАЛ СМЕНЫ";
                    body = "Теперь на TAB открывается справочник: расшифровка значков, скрытые проценты, риски и правила смены.";
                    imageKey = "";
                    iconKey = "shop_journal";
                    accent = new Color(0.75f, 0.65f, 0.4f);
                    break;
                case "scanner":
                    title = "КОЛЬЦО-СКАНЕР";
                    body = "Перед отправкой посылки на ленту нажмите ПКМ, чтобы отсканировать её. Неотсканированный товар принесёт штраф и ошибку.";
                    imageKey = "";
                    iconKey = "shop_scanner";
                    accent = new Color(0.4f, 0.9f, 1f);
                    break;
                case "autoscanner":
                    title = "АВТО-КОЛЬЦО";
                    body = "Кольцо само пикает и сканирует товар, когда вы берёте его в руки. Ручной сканер больше не нужен.";
                    imageKey = "";
                    iconKey = "shop_autoscanner";
                    accent = new Color(1f, 0.45f, 0.55f);
                    break;
                case "treatment":
                    title = "ОТГУЛ";
                    body = "Вы оформили отгул и пролечили грыжу. Скорость и максимальная стамина восстановлены.";
                    imageKey = "";
                    iconKey = "shop_treatment";
                    accent = new Color(0.55f, 1f, 0.85f);
                    break;
                case "pvz_camera":
                    title = "КАМЕРА ПВЗ";
                    body = "Время ожидания клиента в ПВЗ увеличено на 20%.";
                    imageKey = "";
                    iconKey = "shop_pvz_camera";
                    accent = new Color(0.45f, 0.85f, 1f);
                    break;
                case "pvz_fitting":
                    title = "ПРИМЕРОЧНЫЕ ПВЗ";
                    body = "Новые клиенты ПВЗ приходят на 10 секунд реже.";
                    imageKey = "";
                    iconKey = "shop_pvz_fitting";
                    accent = new Color(0.85f, 0.7f, 1f);
                    break;
                case "forklift":
                    title = "ПОГРУЗЧИК";
                    body = "Погрузчик стоит у магазина. Садитесь на E, подъезжайте к любой посылке и берите её на E. Он чуть медленнее бега, зато не тратит выносливость и берёт любой груз.";
                    imageKey = "forklift";
                    iconKey = "shop_forklift";
                    accent = new Color(1f, 0.72f, 0.2f);
                    break;
                case "energy":
                    title = "ЭНЕРГЕТИК";
                    body = "Максимальная выносливость увеличена до 200 и полностью восстановлена. Теперь хватит на две тяжёлые ходки подряд.";
                    imageKey = "";
                    iconKey = "shop_energy";
                    accent = new Color(1f, 0.62f, 0.18f);
                    break;
                case "rohlja":
                    title = "РОХЛЯ";
                    body = "Рохля теперь стоит у магазина. Подойдите к ней и нажмите E, чтобы взять управление. Она нужна для тяжёлых и крупногабаритных посылок.";
                    imageKey = "rohlja";
                    iconKey = "shop_rohlja";
                    accent = new Color(0.35f, 0.8f, 1f);
                    break;
                case "hazmat":
                    title = "ХБЗ";
                    body = "Химическая защита надета. Радиоактивные посылки больше не отнимают здоровье при переноске.";
                    imageKey = "trait_radioactive";
                    iconKey = "shop_hazmat";
                    accent = new Color(0.5f, 1f, 0.45f);
                    break;
                case "sneakers":
                    title = "КРОССОВКИ";
                    body = "Кроссовки надеты. Shift — бег, Ctrl — приседание. Работает и с грузом в руках.";
                    imageKey = "";
                    iconKey = "shop_sneakers";
                    accent = new Color(0.45f, 1f, 0.85f);
                    break;
                case "pills":
                    title = "ТАБЛЕТКИ";
                    body = "Таблетки лежат в кармане. Нажмите H, чтобы восстановить 55 здоровья. Можно купить несколько.";
                    imageKey = "";
                    iconKey = "shop_pills";
                    accent = new Color(1f, 0.55f, 0.6f);
                    break;
                case "ladder":
                    title = "ЛЕСТНИЦА";
                    body = "Лестница теперь в инвентаре. Подойдите к конвейеру и нажмите E, чтобы поставить мостик. После перехода она вернётся в инвентарь.";
                    imageKey = "ladder";
                    iconKey = "shop_ladder";
                    accent = new Color(0.9f, 0.82f, 0.5f);
                    break;
                case "vest":
                    title = "ВЕТРОВКА";
                    body = "Ветровка надета. Скорость передвижения увеличена на 10%.";
                    imageKey = "";
                    iconKey = "shop_vest";
                    accent = new Color(0.4f, 0.75f, 1f);
                    break;
                case "cap":
                    title = "КЕПКА";
                    body = "Кепка надета. Шанс разбить стекло или повредить хрупкий груз снижен на 15%.";
                    imageKey = "trait_fragile";
                    iconKey = "shop_cap";
                    accent = new Color(1f, 0.82f, 0.35f);
                    break;
                case "detector":
                    title = "ДЕТЕКТОР";
                    body = "Детектор ослаблен. Шанс обнаружить контрабанду на ленте снижен вдвое.";
                    imageKey = "trait_contraband";
                    iconKey = "shop_detector";
                    accent = new Color(1f, 0.45f, 0.45f);
                    break;
                case "phone":
                    title = "ТЕЛЕФОН";
                    body = "Телефон заряжен. Время на премиум-заказ и премиум-клиента ПВЗ увеличено на 30%.";
                    imageKey = "trait_premium";
                    iconKey = "shop_phone";
                    accent = new Color(0.55f, 1f, 0.92f);
                    break;
                case "tablet":
                    title = "ПЛАНШЕТ";
                    body = "Планшет с приложением склада. Заказ виден раньше, чем появляется на карточке, поэтому на основной заказ даётся на 25% больше времени.";
                    imageKey = "";
                    iconKey = "shop_tablet";
                    accent = new Color(0.75f, 0.85f, 1f);
                    break;
                default:
                    return false;
            }
            return true;
        }

        private void ShowPurchaseTutorial(string id)
        {
            if (UI == null) return;
            if (!_tutorials.Add("buy_" + id)) return;
            if (!ModalTutorialsEnabled) return;
            string title;
            string body;
            string imageKey;
            string iconKey;
            Color accent;
            if (!GetShopDetails(id, out title, out body, out imageKey, out iconKey, out accent)) return;
            UI.ShowEvent(title, body, "Понятно", accent, imageKey, iconKey);
        }

        public bool TryHireColleague()
        {
            if (IsGameOver || Colleague == null) return false;
            if (KolyFired)
            {
                UI.ShowToast("Коля уволен. Помощи больше не будет.", new Color(1f, 0.55f, 0.45f), 3f);
                return false;
            }
            if (Colleague.OnBreak)
            {
                UI.ShowToast("Коля на перерыве. Вернётся через " +
                    Mathf.CeilToInt(Colleague.BreakTimeLeft) + " с.", new Color(1f, 0.75f, 0.45f), 3f);
                return false;
            }
            if (Colleague.Busy)
            {
                UI.ShowToast("Коля уже занят заказом.", new Color(1f, 0.65f, 0.4f), 3f);
                return false;
            }
            if (Money < ColleaguePrice)
            {
                UI.ShowToast("Не хватает денег на помощь Коли: " +
                    GossnabText.Money(ColleaguePrice), new Color(1f, 0.45f, 0.42f), 3f);
                return false;
            }
            return HireColleague(ColleaguePrice);
        }

        private bool HireColleague(int price)
        {
            if (Colleague == null || Colleague.Busy || Colleague.OnBreak)
            {
                UI.ShowToast("Коля сейчас занят или на перерыве.", new Color(1f, 0.65f, 0.4f), 3f);
                return false;
            }

            Order handledOrder = null;
            Package target = null;
            bool premiumOrder = false;
            if (NormalOrder != null && CanKolyCarry(NormalOrder))
            {
                handledOrder = NormalOrder;
                target = NormalOrder.Target;
            }
            else if (PremiumOrder != null && CanKolyCarry(PremiumOrder))
            {
                handledOrder = PremiumOrder;
                target = PremiumOrder.Target;
                premiumOrder = true;
            }

            if (target == null)
            {
                UI.ShowToast(KolyAcceptsAnyGoods
                        ? (CurrentOrderIsContraband()
                            ? "Коля не берёт контрабанду."
                            : "Коля не видит активного заказа.")
                        : "Коля отказывается: заказ не тяжёлый и не крупногабаритный.",
                    new Color(1f, 0.65f, 0.4f), 3.5f);
                return false;
            }

            Money -= price;
            ColleagueHires++;
            ColleaguePrice *= 2;

            if (Player != null && Player.CarriedPackage == target) Player.DebugReleaseCarried();
            for (int i = 0; i < EquipmentObjects.Count; i++)
            {
                var equipment = EquipmentObjects[i];
                if (equipment != null && equipment.Cargo == target)
                {
                    equipment.Cargo = null;
                    target.DetachFromEquipment();
                    break;
                }
            }

            ColleagueTarget = target;
            if (premiumOrder)
            {
                PremiumOrder = null;
                _nextPremiumDelay = NextPremiumDelay();
            }
            else
            {
                NormalOrder = null;
                _nextNormalDelay = 5f;
            }

            Colleague.Run(target, handledOrder);
            _nextNormalDelay = 5f;
            UI.ShowToast("Коля проснулся и пошёл за заказом. Следующий заказ уже ищется.",
                new Color(0.8f, 0.7f, 1f), 4f);
            SaveGame();
            return true;
        }

        public bool CanKolyCarry(Order order)
        {
            if (KolyFired) return false;
            if (order == null || order.Target == null) return false;
            if (IsRackAwaitingCount(order.Target.Info.RackCode)) return false;
            if (order.Target.Info.HasTrait(CargoTrait.Contraband)) return false;
            if (KolyAcceptsAnyGoods) return true;
            return order.Target.Info.HasTrait(CargoTrait.Heavy) ||
                   order.Target.Info.Section == PackageSection.Oversized;
        }

        public bool CurrentOrderIsContraband()
        {
            return (NormalOrder != null && NormalOrder.Target != null &&
                    NormalOrder.Target.Info.HasTrait(CargoTrait.Contraband)) ||
                   (PremiumOrder != null && PremiumOrder.Target != null &&
                    PremiumOrder.Target.Info.HasTrait(CargoTrait.Contraband));
        }

        public bool CanKolyHelpCurrentOrder()
        {
            return CanKolyCarry(NormalOrder) || CanKolyCarry(PremiumOrder);
        }

        public void DeliverColleaguePackage(Order order, Package package)
        {
            if (order == null || package == null || IsGameOver) return;
            ApplyScanPenalty(package);
            if (IsGameOver) return;
            Vector3 beltPosition = Conveyor.GetPlacementPosition(package.transform.position, package.Size.y);
            package.transform.SetParent(PackageRoot, true);
            package.transform.position = beltPosition;
            package.transform.rotation = Quaternion.identity;
            Conveyor.AcceptPackage(package);
            CompleteColleagueOrder(order, package);
        }

        private void CompleteColleagueOrder(Order order, Package package)
        {
            int reward = order.IsPremium
                ? 480 + Mathf.RoundToInt(420f * order.Progress01)
                : CalculateNormalReward(order, package);
            Money += reward;
            Delivered++;
            if (Audio != null) Audio.PlayDelivery();
            AfterDelivery();
            package.SetHighlightOff();
            if (order.IsPremium) package.Info.IsPremiumTarget = false;
            ColleagueTarget = null;

            UI.ShowToast("Коля доставил заказ  +" + GossnabText.Money(reward),
                new Color(0.4f, 1f, 0.6f), 4f);

            if (Delivered == 1)
            {
                TutorialShopPending = true;
                _shopTutorialDeadline = _gameplayTime + 60f;
                if (World.ShopMarker != null) World.ShopMarker.SetVisible(true);
                UI.ShowHint("Первая доставка оплачена! Загляните в магазин.", 0f);
            }

            if (Delivered >= TargetDeliveries) Win();
        }

        private bool HiringOrderIsHeavy(Order order)
        {
            return order != null && order.Target != null &&
                   (order.Target.Info.HasTrait(CargoTrait.Heavy) ||
                    order.Target.Info.Section == PackageSection.Oversized);
        }

        public void ReleaseSlot(Package package)
        {
            if (package == null || package.Slot == null) return;
            package.Slot.Occupied = false;
            var slot = package.Slot;
            package.Slot = null;
            _pendingSpawns.Add(new PendingSpawn { Slot = slot, At = Time.time + 2.5f });
        }

        private void ProcessPendingSpawns()
        {
            for (int i = _pendingSpawns.Count - 1; i >= 0; i--)
            {
                if (Time.time < _pendingSpawns[i].At) continue;
                var slot = _pendingSpawns[i].Slot;
                _pendingSpawns.RemoveAt(i);
                if (slot == null || slot.Occupied) continue;
                var info = CreateRandomInfo(slot);
                SpawnPackage(slot, info);
            }
        }

        public void ReturnAllPackagesToShelves()
        {
            if (IsGameOver) return;
            _pendingSpawns.Clear();
            int returned = 0;

            for (int i = 0; i < ActivePackages.Count; i++)
            {
                var package = ActivePackages[i];
                if (package == null || package.IsOnConveyor) continue;

                if (Player != null && Player.CarriedPackage == package) Player.DebugReleaseCarried();

                bool wasOnEquipment = false;
                for (int e = 0; e < EquipmentObjects.Count; e++)
                {
                    var equipment = EquipmentObjects[e];
                    if (equipment != null && equipment.Cargo == package)
                    {
                        wasOnEquipment = true;
                        equipment.Cargo = null;
                        package.DetachFromEquipment();
                        break;
                    }
                }

                if (!wasOnEquipment && package.Slot != null && package.Body != null &&
                    package.Body.isKinematic && !package.IsCarried && !package.OnEquipment)
                    continue;

                WarehouseSlot slot = package.Slot;
                if (slot == null)
                {
                    slot = FindFreeSlot(package.Info.Section);
                    if (slot == null)
                    {
                        for (int s = 0; s < _allSlots.Count; s++)
                        {
                            if (!_allSlots[s].Occupied)
                            {
                                slot = _allSlots[s];
                                break;
                            }
                        }
                    }
                    if (slot == null) continue;
                    package.Slot = slot;
                }

                slot.Occupied = true;
                Vector3 shelfPosition = slot.Position +
                                        Vector3.up * ((package.Size.y - 0.82f) * 0.5f + 0.04f);
                package.ReturnToShelf(shelfPosition, slot.Rotation);
                returned++;
            }

            UI.ShowToast("Товары возвращены на полки: " + returned,
                new Color(0.55f, 0.9f, 0.65f), 3.5f);
        }

        private void RemovePackage(Package package, bool destroy)
        {
            if (package == null) return;
            ActivePackages.Remove(package);
            if (destroy)
            {
                Destroy(package.gameObject);
            }
        }

        private void SpawnInitialPackages()
        {
            bool plainAssigned = false;
            for (int i = 0; i < _allSlots.Count; i++)
            {
                var slot = _allSlots[i];
                if (slot.Occupied) continue;
                PackageInfo info;
                if (!plainAssigned && slot.Section == PackageSection.Medium)
                {
                    info = CreatePlainFirstOrderInfo(slot);
                    plainAssigned = true;
                }
                else
                {
                    info = CreateRandomInfo(slot);
                }
                SpawnPackage(slot, info);
            }
        }

        private PackageInfo CreatePlainFirstOrderInfo(WarehouseSlot slot)
        {
            return new PackageInfo
            {
                Number = NextPackageNumber(),
                RackCode = slot.RackCode,
                Section = PackageSection.Medium,
                Trait = CargoTrait.Normal,
                SecondaryTrait = CargoTrait.Normal,
                Content = "Книги",
                Weight = Random.Range(8f, 14f)
            };
        }

        private Package SpawnPackage(WarehouseSlot slot, PackageInfo info)
        {
            if (slot == null) return null;
            slot.Occupied = true;
            float packageHeight = info.Section == PackageSection.Oversized ? 1.15f :
                info.Section == PackageSection.Small ? 0.55f :
                info.Section == PackageSection.Premium ? 0.78f : 0.82f;
            Vector3 basePos = slot.Position +
                              Vector3.up * ((packageHeight - 0.82f) * 0.5f + 0.04f);
            var package = Package.Create(this, info, basePos, slot.Rotation, PackageRoot);
            package.Slot = slot;
            ActivePackages.Add(package);
            return package;
        }

        // Spawns a standalone package for tutorial screenshots; it is not part of the shift.
        public Package CreateTutorialPackage(CargoTrait trait, Vector3 position, float yaw)
        {
            PackageSection section = trait == CargoTrait.Premium
                ? PackageSection.Premium
                : trait == CargoTrait.Heavy ? PackageSection.Oversized : PackageSection.Medium;
            var info = new PackageInfo
            {
                Number = NextPackageNumber(),
                RackCode = "A1",
                Section = section,
                Trait = trait,
                Content = trait == CargoTrait.Valuable ? "Ценности" : "Электроника",
                Weight = trait == CargoTrait.Heavy ? 48f : 12f,
                ValuableReward = 900
            };
            return Package.Create(this, info, position, Quaternion.Euler(0f, yaw, 0f), PackageRoot);
        }

        private PackageInfo CreateRandomInfo(WarehouseSlot slot)
        {
            var info = new PackageInfo
            {
                Number = NextPackageNumber(),
                RackCode = slot.RackCode,
                Section = slot.Section,
                Content = RandomContent(),
                Weight = 1f,
                Trait = CargoTrait.Normal
            };

            if (slot.Section == PackageSection.Premium)
            {
                info.Trait = CargoTrait.Premium;
                info.Weight = Random.Range(3f, 9f);
            }
            else
            {
                float roll = Random.value;
                if (slot.Section == PackageSection.Oversized)
                {
                    if (roll < 0.34f) info.Trait = CargoTrait.Heavy;
                    else if (roll < 0.47f) info.Trait = CargoTrait.Glass;
                    else if (roll < 0.58f) info.Trait = CargoTrait.Fragile;
                    else if (roll < 0.65f) info.Trait = CargoTrait.Radioactive;
                    else if (roll < 0.74f) info.Trait = CargoTrait.Contraband;
                }
                else if (slot.Section == PackageSection.Medium)
                {
                    if (roll < 0.16f) info.Trait = CargoTrait.Heavy;
                    else if (roll < 0.31f) info.Trait = CargoTrait.Glass;
                    else if (roll < 0.49f) info.Trait = CargoTrait.Fragile;
                    else if (roll < 0.56f) info.Trait = CargoTrait.Radioactive;
                    else if (roll < 0.63f) info.Trait = CargoTrait.Contraband;
                }
                else
                {
                    if (roll < 0.10f) info.Trait = CargoTrait.Glass;
                    else if (roll < 0.30f) info.Trait = CargoTrait.Fragile;
                    else if (roll < 0.37f) info.Trait = CargoTrait.Radioactive;
                    else if (roll < 0.44f) info.Trait = CargoTrait.Contraband;
                    else if (roll < 0.49f) info.Trait = CargoTrait.Heavy;
                }
            }

            if (info.Content == "Посуда" && info.Trait != CargoTrait.Premium)
            {
                info.Trait = CargoTrait.Fragile;
            }
            else if (info.Content == "Косметика" && info.Trait != CargoTrait.Premium && Random.value < 0.45f)
            {
                info.Trait = CargoTrait.Fragile;
            }

            if (!GlassAllowed && info.Trait == CargoTrait.Glass)
            {
                info.Trait = CargoTrait.Fragile;
            }

            if (info.Trait == CargoTrait.Normal && slot.Section != PackageSection.Premium &&
                Random.value < 0.08f)
            {
                info.Trait = CargoTrait.Valuable;
                info.Content = "Ценности";
                info.ValuableReward = Random.Range(650, 1151);
            }

            if (IsHardcore && info.Trait != CargoTrait.Premium && Random.value < ExtraTraitChance)
            {
                CargoTrait[] extraOptions =
                {
                    CargoTrait.Heavy, CargoTrait.Glass, CargoTrait.Fragile,
                    CargoTrait.Radioactive, CargoTrait.Contraband
                };
                var extra = extraOptions[Random.Range(0, extraOptions.Length)];
                if (extra != info.Trait && (GlassAllowed || extra != CargoTrait.Glass) &&
                    !ForbiddenTraitCombo(info.Trait, extra))
                {
                    info.SecondaryTrait = extra;
                }
            }

            switch (slot.Section)
            {
                case PackageSection.Oversized:
                    info.Weight = info.Trait == CargoTrait.Heavy ? Random.Range(42f, 68f) : Random.Range(18f, 35f);
                    break;
                case PackageSection.Small:
                    info.Weight = info.Trait == CargoTrait.Heavy ? Random.Range(15f, 24f) : Random.Range(1f, 6f);
                    break;
                case PackageSection.Premium:
                    info.Weight = Random.Range(3f, 9f);
                    break;
                default:
                    info.Weight = info.Trait == CargoTrait.Heavy ? Random.Range(30f, 52f) : Random.Range(6f, 17f);
                    break;
            }

            if (info.SecondaryTrait == CargoTrait.Heavy)
            {
                info.Weight = Mathf.Max(info.Weight, 34f);
            }
            return info;
        }

        private static bool ForbiddenTraitCombo(CargoTrait primary, CargoTrait secondary)
        {
            if (primary == secondary) return true;
            if (primary == CargoTrait.Premium || secondary == CargoTrait.Premium) return true;
            if ((primary == CargoTrait.Valuable && secondary == CargoTrait.Contraband) ||
                (primary == CargoTrait.Contraband && secondary == CargoTrait.Valuable)) return true;
            if ((primary == CargoTrait.Glass && secondary == CargoTrait.Fragile) ||
                (primary == CargoTrait.Fragile && secondary == CargoTrait.Glass)) return true;
            return false;
        }

        private int NextPackageNumber()
        {
            for (int attempt = 0; attempt < 30; attempt++)
            {
                int number = Random.Range(1000, 9999);
                if (_usedNumbers.Add(number)) return number;
            }
            return Random.Range(10000, 99999);
        }

        private string RandomContent()
        {
            string[] contents =
            {
                "Электроника", "Косметика", "Одежда", "Книги", "Бытовая химия",
                "Инструменты", "Продукты", "Спорттовары", "Игрушки", "Аксессуары",
                "Посуда", "Товары для дома", "Зоотовары", "Канцелярия"
            };
            return contents[Random.Range(0, contents.Length)];
        }

        private WarehouseSlot FindFreeSlot(PackageSection section)
        {
            for (int i = 0; i < _allSlots.Count; i++)
            {
                if (!_allSlots[i].Occupied && _allSlots[i].Section == section) return _allSlots[i];
            }
            return null;
        }

        private bool TutorialOnce(string key)
        {
            bool first = _tutorials.Add(key);
            return first && ModalTutorialsEnabled;
        }

        public void SetModalTutorials(bool enabled)
        {
            ModalTutorialsEnabled = enabled;
            PlayerPrefs.SetInt("gossnab_modal_tutorials", enabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void LateUpdate()
        {
            if (!Started)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                return;
            }
            bool shouldLock = CanPlay;
            Cursor.lockState = shouldLock ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !shouldLock;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) SaveGame();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) SaveGame();
        }

        private void OnApplicationQuit()
        {
            SaveGame();
        }

        public void RestartGame()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void ReturnToMainMenu()
        {
            SaveGame();
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void DebugGiveAll()
        {
            HasRohlja = true;
            HasHazmat = true;
            HasCart = false;
            HasLadder = true;
            HasVest = true;
            HasCap = true;
            HasDetector = true;
            HasPhone = true;
            HasTablet = true;
            HasJournal = true;
            HasSneakers = true;
            HasForkliftUpgrade = true;
            HasKolyUpgrade = true;
            Pills += 5;
            HasEnergyDrink = true;
            Stamina = StaminaMax;
            HasForklift = true;
            SpawnEquipment(EquipmentType.Rohlja);
            SpawnEquipment(EquipmentType.Forklift);
        }

        private EquipmentObject SpawnEquipment(EquipmentType type)
        {
            for (int i = 0; i < EquipmentObjects.Count; i++)
            {
                if (EquipmentObjects[i] != null && EquipmentObjects[i].Type == type) return EquipmentObjects[i];
            }

            var go = new GameObject("EQUIPMENT_" + type);
            go.transform.SetParent(transform);
            switch (type)
            {
                case EquipmentType.Rohlja:
                    go.transform.position = new Vector3(-6.2f, 0.06f, -18.5f);
                    go.transform.rotation = Quaternion.Euler(0f, 10f, 0f);
                    break;
                case EquipmentType.Cart:
                    go.transform.position = new Vector3(-6.2f, 0.06f, -21f);
                    go.transform.rotation = Quaternion.Euler(0f, 10f, 0f);
                    break;
                case EquipmentType.Forklift:
                    go.transform.position = new Vector3(5.5f, 0.06f, -24.5f);
                    go.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
                    break;
                default:
                    go.transform.position = new Vector3(-6.2f, 0.06f, -24.5f);
                    go.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                    break;
            }
            var equipment = go.AddComponent<EquipmentObject>();
            equipment.Setup(type, this);
            EquipmentObjects.Add(equipment);
            return equipment;
        }

        public bool DeployLadder(Vector3 playerPosition)
        {
            if (!HasLadder || DeployedLadder != null || Conveyor == null || Player == null) return false;
            var ladder = SpawnEquipment(EquipmentType.Ladder);
            if (ladder == null) return false;

            float z = Mathf.Clamp(playerPosition.z, Conveyor.StartZ + 1.2f, Conveyor.EndZ - 1.2f);
            ladder.transform.position = new Vector3(0f, Conveyor.TopY - 0.5f, z);
            ladder.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            ladder.DeployAsBridge();
            DeployedLadder = ladder;
            _ladderOffGrace = 0.9f;
            Conveyor.SetCrossable(false);

            float side = playerPosition.x <= 0f ? -1f : 1f;
            Vector3 seat = new Vector3(side * 1.7f, ladder.BridgeTopY + 0.04f, z);
            float yaw = side < 0f ? 90f : -90f;
            Player.SeatOnLadder(seat, yaw);
            UI.ShowToast("Лестница-мостик поставлена. Идите вперёд.", new Color(0.9f, 0.85f, 0.55f), 3.5f);
            return true;
        }

        private void TickLadderBridge(float dt)
        {
            if (DeployedLadder == null || Player == null) return;
            if (_ladderOffGrace > 0f)
            {
                _ladderOffGrace -= dt;
                return;
            }

            Vector3 p = Player.transform.position;
            Vector3 b = DeployedLadder.transform.position;
            bool onBridge = Mathf.Abs(p.x) <= 2.2f &&
                            Mathf.Abs(p.z - b.z) <= 0.55f &&
                            p.y >= DeployedLadder.BridgeTopY - 0.35f;
            if (!onBridge) ReturnLadderToInventory();
        }

        private void ReturnLadderToInventory()
        {
            if (DeployedLadder == null) return;
            var ladder = DeployedLadder;
            DeployedLadder = null;
            EquipmentObjects.Remove(ladder);
            if (ladder != null) Destroy(ladder.gameObject);
            Conveyor.SetCrossable(false);
            UI.ShowToast("Лестница снова в инвентаре. Поставьте её в другом месте.", new Color(0.9f, 0.85f, 0.55f), 3.5f);
        }

        public EquipmentObject GetNearestEquipment(Vector3 position, float maxDistance)
        {
            EquipmentObject best = null;
            float bestDistance = maxDistance;
            for (int i = 0; i < EquipmentObjects.Count; i++)
            {
                var equipment = EquipmentObjects[i];
                if (equipment == null || equipment.IsBridge) continue;
                float distance = Vector3.Distance(position, equipment.transform.position);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = equipment;
                }
            }
            return best;
        }

        public void DebugShowCameras()
        {
            CamerasActive = true;
            SlowWorkerWarningShown = true;
            if (World != null && World.SecurityCameras != null)
            {
                World.SecurityCameras.SetActive(true);
            }
        }

        public void DebugRemoveCameras()
        {
            DisableIdlePenalty();
        }

        public void DebugTriggerHardcoreEvent(int index)
        {
            HardcoreEventTriggered = true;
            HardcoreEventIndex = index;
            switch (index)
            {
                case 0: TriggerScannerEvent(); break;
                case 1: TriggerSealedRacksEvent(); break;
                case 2: TriggerPhoneConfiscationEvent(); break;
                case 3: TriggerHerniaEvent(); break;
                default: TriggerKolyFiredEvent(); break;
            }
        }

        public void DebugTriggerPvzEventForTest()
        {
            SecondHardcoreEventTriggered = true;
            TriggerPvzEvent();
        }

        public void DebugTriggerPremium()
        {
            TriggerPremiumOrder();
        }

        public void DebugDeliverCurrent()
        {
            if (Player != null && Player.CarriedPackage != null) Player.DebugReleaseCarried();
            Order order = PremiumOrder ?? NormalOrder;
            if (order == null || order.Target == null) return;
            var package = order.Target;
            package.transform.SetParent(PackageRoot, true);
            package.transform.position = new Vector3(0f, Conveyor.TopY + package.Size.y * 0.5f + 0.02f,
                Conveyor.StartZ + 2f);
            PlacePackageOnConveyor(package);
        }

        public void DebugWin()
        {
            Delivered = TargetDeliveries;
            Win();
        }

        public void DebugLose()
        {
            Lose("DEBUG: принудительное увольнение.");
        }

        public string GetColleagueHint()
        {
            if (NormalOrder == null || NormalOrder.Target == null) return "Нет активного заказа";
            return CanKolyCarry(NormalOrder) ? "Готов помочь" : "Сейчас не нужен";
        }
    }
}
