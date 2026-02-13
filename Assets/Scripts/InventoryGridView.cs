using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class InventoryGridView : MonoBehaviour
{
    [Header("Grid")]
    [SerializeField] private int gridWidth = 10;
    [SerializeField] private int gridHeight = 4;

    [Header("References")]
    [SerializeField] private RectTransform gridRoot;
    [SerializeField] private RectTransform itemsLayer;
    [SerializeField] private GameObject rowPrefab;
    [SerializeField] private Image cellPrefab;
    [SerializeField] private Image itemPrefab;

    [Header("Items")]
    [SerializeField] private ItemData[] _startingItems;

    private InventoryGrid _grid;
    private Image[,] _cells;
    private Dictionary<PlacedItem, RectTransform> _visuals = new();

    private bool _dragging;
    private ItemData _dragData;
    private bool _dragRotated;
    private bool _originRotated;
    private RectTransform _dragVisual;
    private int _originX, _originY;

    private void Awake()
    {
        _grid = new InventoryGrid(gridWidth, gridHeight);
        _cells = new Image[gridWidth, gridHeight];

        BuildCells();
    }

    private IEnumerator Start()
    {
        yield return null;
        PlaceStartingItems();
    }

    private void Update()
    {
        if (_dragging)
            HandleDrag();
        else if (Mouse.current.leftButton.wasPressedThisFrame)
            TryPickUp();
    }

    private void BuildCells()
    {
        for (int y = 0; y < gridHeight; y++)
        {
            var row = Instantiate(rowPrefab, gridRoot).transform;
            for (int x = 0; x < gridWidth; x++)
            {
                var cell = Instantiate(cellPrefab, row);
                _cells[x, y] = cell;
            }
        }
    }

    private void PlaceStartingItems()
    {
        foreach (var itemData in _startingItems)
            PlaceItem(itemData);
    }

    private void PlaceItem(ItemData itemData)
    {
        for (int y = 0; y < gridHeight; y++)
        {
            bool placed = false;
            for (int x = 0; x < gridWidth; x++)
            {
                if(!_grid.CanPlace(itemData, x, y, false))
                    continue;

                var placedItem = _grid.Place(itemData, x, y, false);
                CreateVisual(placedItem);
                placed = true;
                break;
            }

            if (placed)
                break;
        }
    }

    private void CreateVisual(PlacedItem placedItem)
    {
        var itemVisual = Instantiate(itemPrefab, itemsLayer);
        itemVisual.sprite = placedItem.GetIcon();

        var rt = itemVisual.rectTransform;
        rt.pivot = new Vector2(0.5f, 0.5f);
        PositionVisual(rt, placedItem.GetX(), placedItem.GetY(), placedItem.GetWidth(), placedItem.GetHeight());

        _visuals[placedItem] = rt;
    }

    private void PositionVisual(RectTransform rt, int x, int y, int w, int h, bool rotated = false)
    {
        var firstCell = _cells[x, y].rectTransform;
        var lastCell = _cells[x + w - 1, y + h - 1].rectTransform;

        var cornersA = new Vector3[4];
        var cornersB = new Vector3[4];
        firstCell.GetWorldCorners(cornersA);
        lastCell.GetWorldCorners(cornersB);

        rt.position = (cornersA[1] + cornersB[3]) / 2f;

        var cellW = firstCell.rect.width;
        var cellH = firstCell.rect.height;

        if (rotated)
        {
            rt.sizeDelta = new Vector2(h * cellW, w * cellH);
            rt.localEulerAngles = new Vector3(0, 0, 90);
        }
        else
        {
            rt.sizeDelta = new Vector2(w * cellW, h * cellH);
            rt.localEulerAngles = Vector3.zero;
        }
    }

    private void TryPickUp()
    {
        var cell = GetCellUnderMouse();
        if (cell == null)
            return;

        var item = _grid.GetItemAt(cell.Value.x, cell.Value.y);
        if (item == null)
            return;

        _dragData = item.GetData();
        _originX = item.GetX();
        _originY = item.GetY();
        _originRotated = item.IsRotated();
        _dragRotated = item.IsRotated();

        _grid.Remove(item);

        _dragVisual = _visuals[item];
        _dragVisual.SetAsLastSibling();
        _visuals.Remove(item);

        _dragging = true;
    }

    private void HandleDrag()
    {
        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            _dragRotated = !_dragRotated;
            UpdateDragSize();
        }

        var mousePos = Mouse.current.position.ReadValue();
        RectTransformUtility.ScreenPointToLocalPointInRectangle(itemsLayer, mousePos, null, out Vector2 local);

        var size = _dragVisual.sizeDelta;
        if (_dragRotated)
            local += new Vector2(size.y / 2f, -size.x / 2f);
        else
            local += new Vector2(size.x / 2f, -size.y / 2f);

        _dragVisual.localPosition = local;

        if (Mouse.current.leftButton.wasPressedThisFrame)
            TryDrop();
        else if (Mouse.current.rightButton.wasPressedThisFrame)
            CancelDrag();
    }

    private void UpdateDragSize()
    {
        int w = _dragRotated ? _dragData.height : _dragData.width;
        int h = _dragRotated ? _dragData.width : _dragData.height;
        var cellRect = _cells[0, 0].rectTransform.rect;

        if (_dragRotated)
        {
            _dragVisual.sizeDelta = new Vector2(h * cellRect.width, w * cellRect.height);
            _dragVisual.localEulerAngles = new Vector3(0, 0, 90);
        }
        else
        {
            _dragVisual.sizeDelta = new Vector2(w * cellRect.width, h * cellRect.height);
            _dragVisual.localEulerAngles = Vector3.zero;
        }
    }

    private void TryDrop()
    {
        var cell = GetCellUnderMouse();
        if (cell != null && _grid.CanPlace(_dragData, cell.Value.x, cell.Value.y, _dragRotated))
        {
            var placed = _grid.Place(_dragData, cell.Value.x, cell.Value.y, _dragRotated);
            PositionVisual(_dragVisual, cell.Value.x, cell.Value.y, placed.GetWidth(), placed.GetHeight(), _dragRotated);
            _visuals[placed] = _dragVisual;
            StopDrag();
        }
        else
        {
            CancelDrag();
        }
    }

    private void CancelDrag()
    {
        var placed = _grid.Place(_dragData, _originX, _originY, _originRotated);
        PositionVisual(_dragVisual, _originX, _originY, placed.GetWidth(), placed.GetHeight(), _originRotated);
        _visuals[placed] = _dragVisual;
        StopDrag();
    }

    private void StopDrag()
    {
        _dragging = false;
        _dragRotated = false;
        _dragVisual = null;
        _dragData = null;
    }

    private Vector2Int? GetCellUnderMouse()
    {
        var mousePos = Mouse.current.position.ReadValue();
        for (int indexY = 0; indexY < gridHeight; indexY++)
            for (int indexX = 0; indexX < gridWidth; indexX++)
                if (RectTransformUtility.RectangleContainsScreenPoint(_cells[indexX, indexY].rectTransform, mousePos))
                    return new Vector2Int(indexX, indexY);

        return null;
    }
}
