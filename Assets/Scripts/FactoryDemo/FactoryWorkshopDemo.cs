using MekaSim.Common;
using MekaSim.FactorySystem;
using MekaSim.VoxelRendering;
using UnityEngine;

namespace MekaSim.FactoryDemo
{
    public sealed class FactoryWorkshopDemo : MonoBehaviour
    {
        private enum BuildingSelection
        {
            Conveyor,
            Machine
        }

        private const float InteractionDistance = 2.5f;
        private const float BuildRayDistance = 30f;
        private const float SlotHitRadius = 0.7f;
        private const float MaximumBuildDistance = 18f;
        private const float OreOffset = 4.5f;
        private const float GridStartOffset = 6f;
        private const float GridSpacing = 1.2f;
        private const float OutputOffset = 2.5f;

        private readonly FactoryConstruction _construction = new FactoryConstruction();
        private FactoryLayout _layout => _construction.Layout;
        private FactoryInventory _inventory => _construction.Inventory;
        private readonly FactoryProductionLine _productionLine =
            new FactoryProductionLine(FactoryRecipe.Starter);
        private readonly Vector3[] _slotPositions = new Vector3[FactoryLayout.SlotCount];
        private readonly Transform[] _slotVisuals = new Transform[FactoryLayout.SlotCount];

        private Camera _targetCamera;
        private Transform _machine;
        private Transform _beltToken;
        private Transform _partMarker;
        private GameObject _workshopRoot;
        private Material _oreMaterial;
        private Material _beltMaterial;
        private Material _machineMaterial;
        private Material _partMaterial;
        private Material _padMaterial;
        private Vector3 _heading;
        private Vector3 _orePosition;
        private Vector3 _outputPosition;
        private string _message;
        private BuildingSelection _selection = BuildingSelection.Conveyor;
        private FactoryOrientation _placementOrientation = FactoryOrientation.Forward;
        private ulong _simulationTick;
        private bool _buildMode = true;

        public FactoryProductionLine ProductionLine => _productionLine;
        public FactoryLayout Layout => _layout;
        public FactoryInventory Inventory => _inventory;

        private void Start()
        {
            _targetCamera = GetComponent<Camera>();
            if (_targetCamera == null)
            {
                Debug.LogError("The factory workshop requires a camera on the player.", this);
                enabled = false;
                return;
            }

            if (!TryBuildWorkshop())
            {
                enabled = false;
            }
        }

        private void FixedUpdate()
        {
            if (!_layout.IsOperational)
            {
                return;
            }

            _simulationTick++;
            _productionLine.Simulate(new SimulationTick(_simulationTick));
            UpdateProductionVisuals();
        }

        private void Update()
        {
            if (KeyboardLayoutSettingsMenu.IsOpen)
            {
                return;
            }

            if (Input.GetKeyDown(KeyCode.B))
            {
                _buildMode = !_buildMode;
                _message = _buildMode
                    ? "Mode construction : installe les convoyeurs et la machine."
                    : "Mode production : approche-toi du gisement et appuie sur E.";
                return;
            }

            if (!_buildMode)
            {
                if (Input.GetKeyDown(KeyCode.E))
                {
                    Interact();
                }

                return;
            }

            if (Input.GetKeyDown(KeyCode.Alpha1))
            {
                _selection = BuildingSelection.Conveyor;
                _message = "Convoyeur selectionne.";
            }

            if (Input.GetKeyDown(KeyCode.Alpha2))
            {
                _selection = BuildingSelection.Machine;
                _message = "Machine selectionnee.";
            }

            if (Input.GetKeyDown(KeyCode.T))
            {
                _placementOrientation = (FactoryOrientation)(((int)_placementOrientation + 1) % 4);
                _message = $"Orientation : {GetOrientationLabel(_placementOrientation)}.";
            }

            if (Input.GetKeyDown(KeyCode.F))
            {
                PlaceSelectedBuilding();
            }

            if (Input.GetKeyDown(KeyCode.X))
            {
                RemoveTargetedBuilding();
            }
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(16f, 104f, 600f, 236f), GUI.skin.box);
            GUILayout.Label("ATELIER DE PRODUCTION");
            GUILayout.Label("Minerai de fer  ->  Convoyeur  ->  Machine  ->  Piece mecanique");
            GUILayout.Label(GetStageDescription());
            GUILayout.Label(_message);
            GUILayout.Label(GetModeControls());
            GUILayout.Label(GetInteractionHint());

            if (_productionLine.Stage == FactoryProductionStage.OnConveyor
                || _productionLine.Stage == FactoryProductionStage.Processing)
            {
                var progressRect = GUILayoutUtility.GetRect(560f, 16f);
                GUI.Box(progressRect, GUIContent.none);
                var fill = progressRect;
                fill.width *= Mathf.Clamp01(_productionLine.Progress);
                GUI.DrawTexture(fill, Texture2D.whiteTexture);
            }

            GUILayout.Label(
                $"Convoyeurs : {_layout.PlacedConveyorCount}/{FactoryLayout.ConveyorSlotCount}    "
                + $"Machine : {(_layout.HasMachine ? "posee" : "absente")}    "
                + $"Minerai transporte : {_productionLine.OreCollectedCount}");
            GUILayout.Label(
                $"Stock de chantier : {_inventory.IronOreCount} fer "
                + $"(convoyeur {FactoryConstructionCosts.ConveyorIronOre}, "
                + $"machine {FactoryConstructionCosts.MachineIronOre})    "
                + $"Pieces en inventaire : {_inventory.MachinePartCount}");
            GUILayout.EndArea();
        }

        private void OnDestroy()
        {
            if (_workshopRoot != null)
            {
                Destroy(_workshopRoot);
            }

            DestroyMaterial(_oreMaterial);
            DestroyMaterial(_beltMaterial);
            DestroyMaterial(_machineMaterial);
            DestroyMaterial(_partMaterial);
            DestroyMaterial(_padMaterial);
        }

        private bool TryBuildWorkshop()
        {
            _heading = transform.forward;
            _heading.y = 0f;
            if (_heading.sqrMagnitude < 0.01f)
            {
                _heading = Vector3.forward;
            }

            _heading.Normalize();
            var origin = transform.position;
            if (!TryGetGroundPosition(origin + _heading * OreOffset, out _orePosition))
            {
                return false;
            }

            for (var slot = 0; slot < FactoryLayout.SlotCount; slot++)
            {
                var position = origin + _heading * (GridStartOffset + slot * GridSpacing);
                if (!TryGetGroundPosition(position, out _slotPositions[slot]))
                {
                    return false;
                }
            }

            var outputProbe = _slotPositions[FactoryLayout.MachineSlotIndex] + _heading * OutputOffset;
            if (!TryGetGroundPosition(outputProbe, out _outputPosition))
            {
                return false;
            }

            _oreMaterial = CreateMaterial(new Color(0.82f, 0.38f, 0.12f));
            _beltMaterial = CreateMaterial(new Color(0.12f, 0.46f, 0.54f));
            _machineMaterial = CreateMaterial(new Color(0.22f, 0.27f, 0.34f));
            _partMaterial = CreateMaterial(new Color(0.95f, 0.72f, 0.2f));
            _padMaterial = CreateMaterial(new Color(0.28f, 0.34f, 0.4f));
            if (_oreMaterial == null || _beltMaterial == null || _machineMaterial == null
                || _partMaterial == null || _padMaterial == null)
            {
                return false;
            }

            _workshopRoot = new GameObject("Factory Workshop");
            CreateStation(
                "Iron Ore Deposit",
                _orePosition + Vector3.up * 0.5f,
                new Vector3(1.4f, 0.9f, 1.4f),
                _oreMaterial);

            for (var slot = 0; slot < FactoryLayout.SlotCount; slot++)
            {
                var isMachineSlot = slot == FactoryLayout.MachineSlotIndex;
                var padMaterial = isMachineSlot ? _partMaterial : _padMaterial;
                CreateStation(
                    isMachineSlot ? "Machine Build Pad" : $"Conveyor Build Pad {slot + 1}",
                    _slotPositions[slot] + Vector3.up * 0.05f,
                    new Vector3(1f, 0.1f, 1f),
                    padMaterial);
            }

            _partMarker = CreateStation(
                "Finished Part",
                _outputPosition + Vector3.up * 0.4f,
                new Vector3(0.65f, 0.65f, 0.65f),
                _partMaterial);
            _partMarker.gameObject.SetActive(false);
            _beltToken = CreateStation(
                "Ore On Conveyor",
                _orePosition + _heading * 0.5f + Vector3.up * 0.38f,
                new Vector3(0.4f, 0.4f, 0.4f),
                _oreMaterial);
            _beltToken.gameObject.SetActive(false);

            _message = $"Stock initial : {FactoryInventory.StartingIronOre} fer. "
                + $"Cout : {FactoryConstructionCosts.ConveyorIronOre} par convoyeur, "
                + $"{FactoryConstructionCosts.MachineIronOre} pour la machine.";
            return true;
        }

        private void PlaceSelectedBuilding()
        {
            if (_productionLine.Stage != FactoryProductionStage.Idle)
            {
                _message = "Attends et recupere la piece avant de modifier la ligne.";
                return;
            }

            if (!TryGetTargetSlot(out var slot))
            {
                _message = "Vise une dalle de construction devant toi, puis appuie sur F.";
                return;
            }

            if (_selection == BuildingSelection.Conveyor)
            {
                var result = _construction.TryPlaceConveyor(slot, _placementOrientation);
                if (result == FactoryConstructionResult.InsufficientMaterials)
                {
                    _message = $"Stock insuffisant : un convoyeur coute "
                        + $"{FactoryConstructionCosts.ConveyorIronOre} fer.";
                    return;
                }

                if (result == FactoryConstructionResult.InvalidPlacement)
                {
                    _message = "Les convoyeurs se placent sur les 4 dalles bleues, pas sur la dalle jaune.";
                    return;
                }

                ReplaceSlotVisual(slot, isMachine: false);
                _message = result == FactoryConstructionResult.Placed
                    ? $"Convoyeur pose ({FactoryConstructionCosts.ConveyorIronOre} fer). Stock : {_inventory.IronOreCount}."
                    : $"Orientation du convoyeur mise a jour sans cout. Stock : {_inventory.IronOreCount}.";
            }
            else
            {
                var result = _construction.TryPlaceMachine(slot, _placementOrientation);
                if (result == FactoryConstructionResult.InsufficientMaterials)
                {
                    _message = $"Stock insuffisant : la machine coute "
                        + $"{FactoryConstructionCosts.MachineIronOre} fer.";
                    return;
                }

                if (result == FactoryConstructionResult.InvalidPlacement)
                {
                    _message = "La machine se place uniquement sur la dalle jaune au bout de la ligne.";
                    return;
                }

                ReplaceSlotVisual(slot, isMachine: true);
                _message = result == FactoryConstructionResult.Placed
                    ? $"Machine posee ({FactoryConstructionCosts.MachineIronOre} fer). Stock : {_inventory.IronOreCount}."
                    : $"Orientation de la machine mise a jour sans cout. Stock : {_inventory.IronOreCount}.";
            }

            if (_layout.IsOperational)
            {
                _message = "Ligne complete ! Appuie sur B pour passer en mode production.";
            }
        }

        private void RemoveTargetedBuilding()
        {
            if (_productionLine.Stage != FactoryProductionStage.Idle)
            {
                _message = "Attends et recupere la piece avant de modifier la ligne.";
                return;
            }

            if (!TryGetTargetSlot(out var slot))
            {
                _message = "Vise une dalle occupee puis appuie sur X pour retirer l'element.";
                return;
            }

            if (!_construction.TryRemoveAt(slot))
            {
                _message = "Aucun element a retirer sur cette dalle.";
                return;
            }

            if (_slotVisuals[slot] != null)
            {
                Destroy(_slotVisuals[slot].gameObject);
                _slotVisuals[slot] = null;
            }

            if (slot == FactoryLayout.MachineSlotIndex)
            {
                _machine = null;
            }

            _message = $"Element retire et rembourse. Stock : {_inventory.IronOreCount} fer.";
        }

        private bool TryGetTargetSlot(out int targetSlot)
        {
            targetSlot = -1;
            var ray = _targetCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f));
            if (!Physics.Raycast(
                    ray,
                    out var hit,
                    BuildRayDistance,
                    Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore))
            {
                return false;
            }

            var hitPosition = new Vector3(hit.point.x, 0f, hit.point.z);
            var playerPosition = transform.position;
            playerPosition.y = 0f;
            var nearestDistance = float.MaxValue;
            for (var slot = 0; slot < FactoryLayout.SlotCount; slot++)
            {
                var slotPosition = new Vector3(_slotPositions[slot].x, 0f, _slotPositions[slot].z);
                var distance = Vector3.Distance(hitPosition, slotPosition);
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    targetSlot = slot;
                }
            }

            var selectedPosition = new Vector3(
                _slotPositions[targetSlot].x,
                0f,
                _slotPositions[targetSlot].z);
            return nearestDistance <= SlotHitRadius
                && Vector3.Distance(playerPosition, selectedPosition) <= MaximumBuildDistance;
        }

        private void ReplaceSlotVisual(int slot, bool isMachine)
        {
            if (_slotVisuals[slot] != null)
            {
                Destroy(_slotVisuals[slot].gameObject);
            }

            var orientation = isMachine
                ? _layout.MachineOrientation
                : GetConveyorOrientation(slot);
            var rotation = GetOrientationRotation(orientation);
            var root = new GameObject(isMachine ? "Production Machine" : $"Conveyor {slot + 1}");
            root.transform.SetParent(_workshopRoot.transform, false);
            root.transform.position = _slotPositions[slot];
            root.transform.rotation = rotation;
            _slotVisuals[slot] = root.transform;

            if (isMachine)
            {
                _machine = CreateChildStation(
                    root.transform,
                    "Machine Body",
                    Vector3.up * 0.85f,
                    new Vector3(1.35f, 1.7f, 1.35f),
                    _machineMaterial);
                CreateChildStation(
                    root.transform,
                    "Machine Input",
                    Vector3.up * 0.85f + Vector3.back * 0.72f,
                    new Vector3(0.42f, 0.42f, 0.16f),
                    _partMaterial);
                return;
            }

            CreateChildStation(
                root.transform,
                "Conveyor Belt",
                Vector3.up * 0.16f,
                new Vector3(0.98f, 0.18f, 0.48f),
                _beltMaterial);
            CreateChildStation(
                root.transform,
                "Conveyor Direction Marker",
                Vector3.up * 0.29f + Vector3.forward * 0.27f,
                new Vector3(0.2f, 0.08f, 0.18f),
                _partMaterial);
        }

        private void Interact()
        {
            if (!_layout.IsOperational)
            {
                _message = "La ligne doit etre complete et orientee vers la machine avant de recolter.";
                return;
            }

            if (IsNear(_orePosition) && _productionLine.CanCollectOre)
            {
                _productionLine.TryCollectOre();
                _message = "Minerai recolte : il est parti sur le convoyeur.";
                UpdateProductionVisuals();
                return;
            }

            if (IsNear(_outputPosition) && _productionLine.TryCollectPart(out var item))
            {
                if (item == FactoryItem.MachinePart)
                {
                    _inventory.AddMachinePart();
                }

                _message = $"{GetItemName(item)} ajoutee a l'inventaire "
                    + $"({_inventory.MachinePartCount}). Retourne au gisement pour recommencer.";
                UpdateProductionVisuals();
                return;
            }

            _message = GetInteractionHint();
        }

        private void UpdateProductionVisuals()
        {
            if (_beltToken == null)
            {
                return;
            }

            var onConveyor = _productionLine.Stage == FactoryProductionStage.OnConveyor;
            _beltToken.gameObject.SetActive(onConveyor);
            _partMarker.gameObject.SetActive(_productionLine.CanCollectPart);

            if (onConveyor)
            {
                var start = _orePosition + _heading * 0.5f + Vector3.up * 0.38f;
                var machinePosition = _slotPositions[FactoryLayout.MachineSlotIndex];
                var end = machinePosition - _heading * 0.8f + Vector3.up * 0.38f;
                _beltToken.position = Vector3.Lerp(start, end, _productionLine.Progress);
            }

            if (_machine != null)
            {
                var processing = _productionLine.Stage == FactoryProductionStage.Processing;
                _machine.localScale = processing
                    ? new Vector3(1.35f, 1.7f + Mathf.PingPong(Time.time * 0.3f, 0.12f), 1.35f)
                    : new Vector3(1.35f, 1.7f, 1.35f);
            }
        }

        private string GetStageDescription()
        {
            if (!_layout.HasAllComponents)
            {
                return $"Construction : {_layout.PlacedConveyorCount}/4 convoyeurs et machine sur la dalle terminale.";
            }

            if (!_layout.IsOperational)
            {
                return "Tout est pose, mais les fleches doivent pointer vers la machine.";
            }

            switch (_productionLine.Stage)
            {
                case FactoryProductionStage.OnConveyor:
                    return "Etape 1/2 : le minerai avance sur le convoyeur.";
                case FactoryProductionStage.Processing:
                    return "Etape 2/2 : la machine transforme le minerai en piece.";
                case FactoryProductionStage.PartReady:
                    return "Piece produite ! Approche-toi de la sortie pour la recuperer.";
                default:
                    return "Ligne operationnelle : recolte le minerai puis recupere la piece.";
            }
        }

        private string GetModeControls()
        {
            return _buildMode
                ? $"Construction : B mode | 1 convoyeur / 2 machine | T orientation ({GetOrientationLabel(_placementOrientation)}) | F poser | X retirer"
                : "Production : B construction | E recolter le minerai ou recuperer la piece";
        }

        private string GetInteractionHint()
        {
            if (_buildMode)
            {
                return _layout.IsOperational
                    ? "Ligne complete : appuie sur B pour passer en mode production."
                    : "Vise une dalle devant toi. Fleches des convoyeurs vers la machine; machine sur la dalle jaune.";
            }

            if (!_layout.IsOperational)
            {
                return "Appuie sur B pour construire ou corriger la ligne.";
            }

            if (_productionLine.CanCollectPart)
            {
                return IsNear(_outputPosition)
                    ? "E  -  recuperer la piece produite"
                    : "La piece est prete. Va la recuperer a la sortie de la machine.";
            }

            if (IsNear(_orePosition))
            {
                return _productionLine.CanCollectOre
                    ? "E  -  ramasser le minerai"
                    : "La ligne est occupee : attends la piece, puis recupere-la.";
            }

            if (_productionLine.Stage == FactoryProductionStage.OnConveyor)
            {
                return "Le minerai avance sur le convoyeur...";
            }

            if (_productionLine.Stage == FactoryProductionStage.Processing)
            {
                return "La machine transforme le minerai selon la recette...";
            }

            return "Approche-toi du gisement et appuie sur E.";
        }

        private bool IsNear(Vector3 target)
        {
            var playerPosition = transform.position;
            playerPosition.y = 0f;
            target.y = 0f;
            return Vector3.Distance(playerPosition, target) <= InteractionDistance;
        }

        private bool TryGetGroundPosition(Vector3 position, out Vector3 groundPosition)
        {
            var rayOrigin = position + Vector3.up * 40f;
            if (Physics.Raycast(
                    rayOrigin,
                    Vector3.down,
                    out var hit,
                    80f,
                    Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore))
            {
                groundPosition = new Vector3(position.x, hit.point.y, position.z);
                return true;
            }

            Debug.LogError(
                "The factory workshop could not find voxel ground below its build area.",
                this);
            groundPosition = default;
            return false;
        }

        private Material CreateMaterial(Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            if (shader == null)
            {
                Debug.LogError("The factory workshop could not find a supported rendering shader.", this);
                return null;
            }

            return new Material(shader)
            {
                color = color
            };
        }

        private Transform CreateStation(string name, Vector3 position, Vector3 scale, Material material)
        {
            var station = CreateChildStation(_workshopRoot.transform, name, Vector3.zero, scale, material);
            station.position = position;
            return station;
        }

        private Transform CreateChildStation(
            Transform parent,
            string name,
            Vector3 localPosition,
            Vector3 scale,
            Material material)
        {
            var gameObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gameObject.name = name;
            gameObject.transform.SetParent(parent, false);
            gameObject.transform.localPosition = localPosition;
            gameObject.transform.localScale = scale;
            gameObject.GetComponent<Collider>().enabled = false;
            gameObject.GetComponent<MeshRenderer>().sharedMaterial = material;
            return gameObject.transform;
        }

        private FactoryOrientation GetConveyorOrientation(int slot)
        {
            _layout.TryGetConveyorOrientation(slot, out var orientation);
            return orientation;
        }

        private Quaternion GetOrientationRotation(FactoryOrientation orientation)
        {
            return Quaternion.LookRotation(_heading, Vector3.up)
                * Quaternion.Euler(0f, (int)orientation * 90f, 0f);
        }

        private static string GetOrientationLabel(FactoryOrientation orientation)
        {
            switch (orientation)
            {
                case FactoryOrientation.Right:
                    return "90 deg droite";
                case FactoryOrientation.Backward:
                    return "180 deg";
                case FactoryOrientation.Left:
                    return "90 deg gauche";
                default:
                    return "vers la machine";
            }
        }

        private static string GetItemName(FactoryItem item)
        {
            return item == FactoryItem.MachinePart ? "Piece mecanique" : "Minerai de fer";
        }

        private static void DestroyMaterial(Material material)
        {
            if (material != null)
            {
                Destroy(material);
            }
        }
    }
}
