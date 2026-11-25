using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Gossnab
{
    public class GameManager : MonoBehaviour
    {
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

        public bool Started;
        public bool IsGameOver;
        public bool Won;
        public int Money;
        public int Delivered;
        public int Errors;
        public int MaxErrors = 5;
        public float Health = 100f;

        public bool HasRohlja;
        public bool HasHazmat;
        public bool HasCart;
        public bool HasLadder;
        public EquipmentObject DeployedLadder;
        public bool IsLadderDeployed { get { return DeployedLadder != null; } }
        private float _ladderOffGrace;
        public bool HasVest;
        public bool HasCap;
        public bool HasDetector;
        public bool HasPhone;
        public int Pills;
        public int ColleagueHires;
        public int ColleaguePrice = 260;

        public float ContrabandRisk = 0.03f;
        public bool TutorialShopPending;

        public float BreakChanceMultiplier { get { return HasCap ? 0.85f : 1f; } }
        public float SpeedMultiplier { get { return HasVest ? 1.1f : 1f; } }
        public float PremiumTimeMultiplier { get { return HasPhone ? 1.3f : 1f; } }
        public float EffectiveContrabandRisk { get { return ContrabandRisk * (HasDetector ? 0.5f : 1f); } }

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

        private class PendingSpawn
        {
            public WarehouseSlot Slot;
            public float At;
        }

        private readonly List<PendingSpawn> _pendingSpawns = new List<PendingSpawn>();

        private void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 60;
            Application.runInBackground = true;
            BuildShopItems();
            BuildWorld();
            SpawnInitialPackages();
            CreatePlayer();
            CreateAudio();
            BuildUI();
            UI.ShowMainMenu();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void CreateAudio()
        {
            var audioGo = new GameObject("AUDIO");
            audioGo.transform.SetParent(transform);
            Audio = audioGo.AddComponent<AudioManager>();
            Audio.Initialize();
            Audio.StartSleepAmbience(new Vector3(-14f, 1.5f, -16.4f));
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
                Description = "Физическая рохля у магазина. Только крупногабаритные посылки. Берите управление на E.",
                Price = 680,
                OneTime = true,
                Accent = new Color(0.35f, 0.75f, 1f),
                Kind = ShopItemKind.Equipment
            });
            ShopItems.Add(new ShopItemDef
            {
                Id = "hazmat",
                Name = "ХБЗ",
                ShortName = "ХБ",
                Description = "Химическая защита. Радиоактивные посылки больше не отнимают здоровье при переноске.",
                Price = 740,
                OneTime = true,
                Accent = new Color(0.5f, 0.95f, 0.4f),
                Kind = ShopItemKind.Equipment
            });
            ShopItems.Add(new ShopItemDef
            {
                Id = "cart",
                Name = "Тележка",
                ShortName = "ТЛ",
                Description = "Физическая тележка. Только средние посылки. Загрузите коробку и везите к ленте.",
                Price = 560,
                OneTime = true,
                Accent = new Color(0.95f, 0.7f, 0.25f),
                Kind = ShopItemKind.Equipment
            });
            ShopItems.Add(new ShopItemDef
            {
                Id = "pills",
                Name = "Таблетки",
                ShortName = "+",
                Description = "Восстанавливают 55 здоровья. Можно купить несколько. Использовать: H.",
                Price = 190,
                OneTime = false,
                Accent = new Color(1f, 0.45f, 0.5f),
                Kind = ShopItemKind.Consumable
            });
            ShopItems.Add(new ShopItemDef
            {
                Id = "ladder",
                Name = "Лестница",
                ShortName = "ЛС",
                Description = "Лестница-мостик. После покупки лежит в инвентаре. Подойдите к ленте и нажмите E, чтобы поставить переход.",
                Price = 480,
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
                Price = 520,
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
                Price = 430,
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
                Price = 820,
                OneTime = true,
                Accent = new Color(1f, 0.35f, 0.38f),
                Kind = ShopItemKind.Equipment
            });
            ShopItems.Add(new ShopItemDef
            {
                Id = "phone",
                Name = "Телефон",
                ShortName = "ТФ",
                Description = "Связь с диспетчером. Увеличивает время на премиум-заказ на 30%.",
                Price = 610,
                OneTime = true,
                Accent = new Color(0.45f, 0.9f, 0.85f),
                Kind = ShopItemKind.Equipment
            });
            ShopItems.Add(new ShopItemDef
            {
                Id = "colleague",
                Name = "Коля",
                ShortName = "KN",
                Description = "Сонный коллега. Донесёт один тяжёлый заказ до ленты. Если заказ не тяжёлый — откажется. Цена ×2 после найма.",
                Price = 260,
                OneTime = false,
                Accent = new Color(0.8f, 0.6f, 0.9f),
                Kind = ShopItemKind.Special
            });
        }

        public void BeginShift()
        {
            if (Started) return;
            Started = true;
            if (Audio != null) Audio.PlayGameplayMusic();
            UI.CloseIntro();
            StartNormalOrder(true);
            UI.ShowHint("Найдите посылку по карточке справа. Если нужна расшифровка — откройте журнал.", 0f);
        }

        private void Update()
        {
            if (!Started || IsGameOver || UI == null) return;

            if (UI.IsBlocking)
            {
                return;
            }

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.tabKey.wasPressedThisFrame)
                {
                    if (UI.ConsumedUiInputThisFrame) return;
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
            TickPremiumSchedule(dt);
            ProcessPendingSpawns();
            TickLadderBridge(dt);

            if (TutorialShopPending && _shopTutorialDeadline > 0f && Time.time >= _shopTutorialDeadline)
            {
                TutorialShopPending = false;
                if (World.ShopMarker != null) World.ShopMarker.SetVisible(false);
                UI.ShowHint("Магазин всё ещё слева у входа. Следующий заказ ждёт на карточке.", 4f);
            }

            if (NormalOrder == null && PremiumOrder == null && !IsGameOver)
            {
                _nextNormalDelay -= dt;
                if (_nextNormalDelay <= 0f)
                {
                    StartNormalOrder(false);
                }
            }
        }

        private void TickOrders(float dt)
        {
            if (NormalOrder != null && PremiumOrder == null)
            {
                NormalOrder.TimeLeft -= dt;
                if (NormalOrder.TimeLeft <= 0f)
                {
                    TimeoutNormalOrder();
                }
            }

            if (PremiumOrder != null)
            {
                PremiumOrder.TimeLeft -= dt;
                if (PremiumOrder.TimeLeft <= 0f)
                {
                    TimeoutPremiumOrder();
                }
            }
        }

        private void TickPremiumSchedule(float dt)
        {
            if (PremiumOrder != null || Delivered < 1 || TutorialShopPending) return;

            if (!_premiumScheduleStarted)
            {
                _premiumScheduleStarted = true;
                _nextPremiumDelay = Random.Range(26f, 42f);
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
            if (NormalOrder != null || PremiumOrder != null) return;

            List<Package> candidates = new List<Package>();
            for (int i = 0; i < ActivePackages.Count; i++)
            {
                var p = ActivePackages[i];
                if (p == null || p.Info == null || p.IsOnConveyor) continue;
                if (p.Info.Section == PackageSection.Premium) continue;
                candidates.Add(p);
            }
            if (candidates.Count == 0)
            {
                _nextNormalDelay = 2f;
                return;
            }

            Package selected = null;
            if (first)
            {
                for (int i = 0; i < candidates.Count; i++)
                {
                    if (candidates[i].Info.Section == PackageSection.Medium && candidates[i].Info.Trait == CargoTrait.Normal)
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
                Duration = Mathf.Max(46f, 94f - Delivered * 0.32f),
                TimeLeft = 0f,
                StartedAt = Time.time
            };
            order.TimeLeft = order.Duration;
            NormalOrder = order;

            string hint = "Найдите посылку #" + selected.Info.Number + " на стеллаже " + selected.Info.RackCode + ".";
            if (first)
            {
                hint = "Найдите посылку по карточке справа.";
            }
            if (!TutorialShopPending)
            {
                UI.ShowHint(hint, first ? 0f : 6f);
            }

            if (selected.Info.Trait == CargoTrait.Contraband && TutorialOnce("contraband"))
            {
                UI.ShowEvent("ОПАСНЫЙ ГРУЗ",
                    "В коробке может быть оружие или контрабанда. На ленте есть шанс, что груз заметят: тогда вас уволят.\n\nЕсли повезёт — оплата в 4 раза выше. Риск растёт после каждой удачной попытки. Не хотите рисковать — отнесите посылку в мусорный контейнер.",
                    "Понятно", new Color(1f, 0.35f, 0.38f));
            }
        }

        private void TriggerPremiumOrder()
        {
            if (IsGameOver || PremiumOrder != null) return;

            Package target = null;
            var premiumCandidates = new List<Package>();
            for (int i = 0; i < ActivePackages.Count; i++)
            {
                var p = ActivePackages[i];
                if (p != null && p.Info.Section == PackageSection.Premium && !p.IsOnConveyor)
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

            float duration = 38f * PremiumTimeMultiplier;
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
            UI.ShowHint("ПРЕМИУМ-ЗАКАЗ! Бросьте текущую посылку и доставьте золотую коробку до конца таймера.", 0f);
            if (TutorialOnce("premium"))
            {
                UI.ShowEvent("ПРЕМИУМ-ЗАКАЗ",
                    "Срочный заказ появился в премиум-зоне. Его таймер идёт отдельно.\n\nБросьте текущую коробку и доставьте золотую посылку на ленту. Успеете — получите крупную премию, опоздаете — штраф.\n\nТелефон в магазине добавляет 30% времени.",
                    "Понятно", new Color(1f, 0.78f, 0.28f));
            }
        }

        private void TimeoutNormalOrder()
        {
            if (NormalOrder == null) return;
            var target = NormalOrder.Target;
            NormalOrder = null;
            _nextNormalDelay = 2.2f;
            AddMistake("Заказ просрочен", 130);
            if (TutorialOnce("timeout"))
            {
                UI.ShowEvent("ВРЕМЯ ВЫШЛО",
                    "Заказ отменён. За слишком долгую доставку списали деньги и засчитали ошибку.\n\nСледите за таймером в правом нижнем углу. Скорость доставки влияет и на размер оплаты.",
                    "Понятно", new Color(1f, 0.55f, 0.35f));
            }
            if (target != null) target.SetHighlightOff();
            UI.ShowHint("Заказ просрочен. Ищем следующий товар...", 3f);
        }

        private void TimeoutPremiumOrder()
        {
            if (PremiumOrder == null) return;
            var target = PremiumOrder.Target;
            PremiumOrder = null;
            _nextPremiumDelay = Random.Range(48f, 80f);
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
                    "Понятно", new Color(1f, 0.4f, 0.4f));
            }
        }

        public void PlacePackageOnConveyor(Package package)
        {
            if (package == null || IsGameOver || package.IsOnConveyor) return;
            Vector3 beltPosition = Conveyor.GetPlacementPosition(package.transform.position, package.Size.y);
            package.transform.SetParent(PackageRoot, true);
            package.transform.position = beltPosition;
            package.transform.rotation = Quaternion.identity;
            var slot = package.Slot;
            ReleaseSlot(package);
            Conveyor.AcceptPackage(package);

            if (package.Info.Trait == CargoTrait.Contraband)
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

            // Wrong item.
            AddMistake("Не та посылка", 120);
            if (TutorialOnce("wrong_package"))
            {
                UI.ShowEvent("НЕ ТА ПОСЫЛКА",
                    "На ленту ушёл не тот товар. Заказ не выполнен, начислен штраф и ошибка.\n\nПеред отправкой сверяйте номер, стеллаж и значки в карточке справа. Нажмите TAB для подробностей.",
                    "Понятно", new Color(1f, 0.55f, 0.25f));
            }
        }

        private void CompleteNormalOrder(Package package)
        {
            var order = NormalOrder;
            NormalOrder = null;
            _nextNormalDelay = 2.4f;

            int reward = CalculateNormalReward(order, package);
            Money += reward;
            Delivered++;
            if (Audio != null) Audio.PlayDelivery();

            string suffix = package.Info.Damaged ? "  (товар помят)" : "";
            UI.ShowToast("+" + GossnabText.Money(reward) + suffix, new Color(0.4f, 1f, 0.6f), 3f);
            UI.ShowHint("Посылка отправлена. Следующий заказ уже готовится.", 3f);

            if (Delivered == 1)
            {
                TutorialShopPending = true;
                _shopTutorialDeadline = Time.time + 60f;
                if (World.ShopMarker != null) World.ShopMarker.SetVisible(true);
                UI.ShowHint("Первая доставка оплачена! Загляните в магазин — на зарплату можно купить снаряжение.", 0f);
            }

            if (Delivered >= 100)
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
            _nextPremiumDelay = Random.Range(48f, 80f);

            int reward = 480 + Mathf.RoundToInt(420f * order.Progress01);
            Money += reward;
            Delivered++;
            if (Audio != null) Audio.PlayDelivery();

            package.Info.IsPremiumTarget = false;
            package.SetHighlightOff();
            UI.ShowToast("ПРЕМИУМ ДОСТАВЛЕН  +" + GossnabText.Money(reward), new Color(1f, 0.82f, 0.3f), 4f);
            UI.ShowHint("Премиум доставлен. Возвращаемся к обычному заказу.", 4f);

            if (Delivered >= 100)
            {
                Win();
            }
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
            if (package.Info.Trait == CargoTrait.Contraband) reward *= 4;
            return Mathf.Max(20, reward);
        }

        public void OnPackagePicked(Package package)
        {
            if (package == null) return;
            if (package == (NormalOrder != null ? NormalOrder.Target : null) ||
                package == (PremiumOrder != null ? PremiumOrder.Target : null))
            {
                UI.ShowHint("Несите посылку к ленте.", 5f);
            }

            if (package.Info.Trait == CargoTrait.Heavy && TutorialOnce("heavy"))
            {
                UI.ShowEvent("ТЯЖЁЛАЯ ПОСЫЛКА",
                    "Тяжёлый груз замедляет и со временем отнимает здоровье. Без снаряжения нести его долго нельзя.\n\nВ магазине есть рохля для тяжёлых посылок. А сонного Колю можно нанять, чтобы он донёс текущий тяжёлый заказ до ленты.",
                    "Понятно", new Color(1f, 0.66f, 0.28f));
            }
            else if (package.Info.Trait == CargoTrait.Radioactive && TutorialOnce("radio"))
            {
                UI.ShowEvent("РАДИОАКТИВНАЯ ПОСЫЛКА",
                    "Посылка фонит. Пока вы её несёте, здоровье падает.\n\nКупите ХБЗ в магазине — с химической защитой переноска безопасна.",
                    "Понятно", new Color(0.6f, 1f, 0.35f));
            }
            else if (package.Info.Trait == CargoTrait.Contraband && TutorialOnce("contraband"))
            {
                UI.ShowEvent("ОПАСНЫЙ ГРУЗ",
                    "В коробке может быть оружие или контрабанда. На ленте есть шанс, что груз заметят: тогда вас уволят.\n\nЕсли повезёт — оплата в 4 раза выше. Риск растёт после каждой удачной попытки. Не хотите рисковать — отнесите посылку в мусорный контейнер.",
                    "Понятно", new Color(1f, 0.35f, 0.38f));
            }
            else if (package.Info.Trait == CargoTrait.Glass && TutorialOnce("glass_pickup"))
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
                    _nextNormalDelay = 2f;
                }
                if (PremiumOrder != null && PremiumOrder.Target == package)
                {
                    PremiumOrder = null;
                    _nextPremiumDelay = Random.Range(48f, 80f);
                }
            }

            if (Audio != null) Audio.PlayGlassBreak();
            AddMistake("Разбито стекло", 340);
            if (TutorialOnce("glass_broken"))
            {
                UI.ShowEvent("СТЕКЛО РАЗБИЛОСЬ",
                    "Товар разбился при ударе. Стоимость ущерба вычли из зарплаты, а ошибка засчитана.\n\nСтекло нельзя бросать и бить о стены. Кепка из магазина снижает шанс разбить хрупкий груз.",
                    "Понятно", new Color(0.5f, 0.85f, 1f));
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
                    "Понятно", new Color(1f, 0.75f, 0.35f));
            }
            else
            {
                UI.ShowToast("Хрупкий груз помят — стоимость снижена", new Color(1f, 0.72f, 0.3f), 3f);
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

            bool wasTarget = NormalOrder != null && package == NormalOrder.Target;
            if (wasTarget)
            {
                NormalOrder = null;
                _nextNormalDelay = 1.5f;
                UI.ShowHint("Опасный груз утилизирован. Скоро поступит новый заказ.", 4f);
            }
            else
            {
                UI.ShowToast("Посылка отправлена в мусор", new Color(0.7f, 0.85f, 0.7f), 2.5f);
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
            UI.ShowEnd(false, "ВАС УВОЛИЛИ", reason + "\n\nРабочий инвентарь изъят. Смена окончена.");
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Win()
        {
            if (IsGameOver) return;
            IsGameOver = true;
            Won = true;
            if (Audio != null) Audio.PlayWinMusic();
            UI.ShowEnd(true, "БОСС СКЛАДА",
                "100 посылок отправлены. Вы выжили на этой смене и стали боссом склада Ozon.\n\nТеперь конвейер работает на вас.");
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
            if (Audio != null) Audio.PlayUiClick();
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
                case "hazmat": return HasHazmat;
                case "cart": return HasCart;
                case "ladder": return HasLadder;
                case "vest": return HasVest;
                case "cap": return HasCap;
                case "detector": return HasDetector;
                case "phone": return HasPhone;
                default: return false;
            }
        }

        public int GetPrice(ShopItemDef item)
        {
            if (item.Id == "colleague") return ColleaguePrice;
            if (item.Id == "pills") return item.Price;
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

            if (id == "colleague")
            {
                return HireColleague(price);
            }

            Money -= price;
            switch (id)
            {
                case "rohlja":
                    HasRohlja = true;
                    SpawnEquipment(EquipmentType.Rohlja);
                    UI.ShowToast("Рохля у магазина. Подойдите и нажмите E, чтобы взять управление.", new Color(0.45f, 0.9f, 1f), 4f);
                    break;
                case "hazmat":
                    HasHazmat = true;
                    UI.ShowToast("ХБЗ надет. Радиация больше не страшна.", new Color(0.55f, 1f, 0.45f));
                    break;
                case "cart":
                    HasCart = true;
                    SpawnEquipment(EquipmentType.Cart);
                    UI.ShowToast("Тележка у магазина. Возите на ней средние посылки.", new Color(0.95f, 0.78f, 0.35f), 4f);
                    break;
                case "pills":
                    Pills++;
                    UI.ShowToast("Таблетки в кармане. Использовать: H", new Color(1f, 0.55f, 0.6f));
                    break;
                case "ladder":
                    HasLadder = true;
                    UI.ShowToast("Лестница в инвентаре. Подойдите к ленте и нажмите E, чтобы поставить мостик.", new Color(0.9f, 0.85f, 0.55f), 4f);
                    break;
                case "vest":
                    HasVest = true;
                    UI.ShowToast("Ветровка надета. Скорость +10%.", new Color(0.45f, 0.8f, 1f));
                    break;
                case "cap":
                    HasCap = true;
                    UI.ShowToast("Кепка надета. Шанс разбить хрупкий груз снижен на 15%.", new Color(0.9f, 0.75f, 0.3f));
                    break;
                case "detector":
                    HasDetector = true;
                    UI.ShowToast("Детектор ослаблен. Риск контрабанды снижен вдвое.", new Color(0.7f, 0.85f, 1f));
                    break;
                case "phone":
                    HasPhone = true;
                    UI.ShowToast("Телефон заряжен. Время на премиум +30%.", new Color(0.5f, 0.95f, 0.9f));
                    break;
            }

            return true;
        }

        private bool HireColleague(int price)
        {
            Package target = null;
            if (NormalOrder != null && NormalOrder.Target != null && NormalOrder.Target.Info.Trait == CargoTrait.Heavy)
            {
                target = NormalOrder.Target;
            }
            else if (PremiumOrder != null && PremiumOrder.Target != null && PremiumOrder.Target.Info.Trait == CargoTrait.Heavy)
            {
                target = PremiumOrder.Target;
            }

            if (target == null)
            {
                UI.ShowToast("Коля отказывается: текущий заказ не тяжёлый.", new Color(1f, 0.65f, 0.4f), 3.5f);
                return false;
            }

            Money -= price;
            ColleagueHires++;
            ColleaguePrice *= 2;

            if (Player.CarriedPackage == target)
            {
                // The package is in hand; release it before teleporting.
                target.transform.SetParent(PackageRoot, true);
                target.Release(Vector3.zero, false);
            }

            target.transform.SetParent(PackageRoot, true);
            target.transform.position = new Vector3(0f, Conveyor.TopY + target.Size.y * 0.5f + 0.02f,
                Conveyor.StartZ + 2.2f);
            target.transform.rotation = Quaternion.identity;
            PlacePackageOnConveyor(target);
            UI.ShowToast("Коля донёс тяжёлую посылку до ленты. Цена помощи выросла.", new Color(0.8f, 0.7f, 1f), 4f);
            return true;
        }

        private bool HiringOrderIsHeavy(Order order)
        {
            return order != null && order.Target != null && order.Target.Info.Trait == CargoTrait.Heavy;
        }

        private void ReleaseSlot(Package package)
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
            for (int i = 0; i < _allSlots.Count; i++)
            {
                var slot = _allSlots[i];
                if (slot.Occupied) continue;
                var info = CreateRandomInfo(slot);
                SpawnPackage(slot, info);
            }
        }

        private Package SpawnPackage(WarehouseSlot slot, PackageInfo info)
        {
            if (slot == null) return null;
            slot.Occupied = true;
            Vector3 basePos = slot.Position;
            var package = Package.Create(this, info, basePos, slot.Rotation, PackageRoot);
            package.Slot = slot;
            ActivePackages.Add(package);
            return package;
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
            return info;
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
            return _tutorials.Add(key);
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

        public void RestartGame()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void ReturnToMainMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void DebugGiveAll()
        {
            HasRohlja = true;
            HasHazmat = true;
            HasCart = true;
            HasLadder = true;
            HasVest = true;
            HasCap = true;
            HasDetector = true;
            HasPhone = true;
            Pills += 5;
            SpawnEquipment(EquipmentType.Rohlja);
            SpawnEquipment(EquipmentType.Cart);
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
            Delivered = 100;
            Win();
        }

        public void DebugLose()
        {
            Lose("DEBUG: принудительное увольнение.");
        }

        public string GetColleagueHint()
        {
            if (NormalOrder == null || NormalOrder.Target == null) return "Нет активного заказа";
            return NormalOrder.Target.Info.Trait == CargoTrait.Heavy ? "Готов помочь" : "Сейчас не нужен";
        }
    }
}





