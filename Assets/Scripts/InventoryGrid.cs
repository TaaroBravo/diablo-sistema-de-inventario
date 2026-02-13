using System.Collections.Generic;
using UnityEngine;

public class InventoryGrid
{
   private readonly int _width;
   private readonly int _height;
   private PlacedItem[,] _cells;
   private List<PlacedItem> _items = new List<PlacedItem>();

   public int GetWidth() => _width;
   public int GetHeight() => _height;

   public InventoryGrid(int width, int height)
   {
      _width = width;
      _height = height;
      
      _cells = new PlacedItem[width, height];
      _items = new List<PlacedItem>();
   }

   public bool CanPlace(ItemData data, int x, int y, bool rotated)
   {
      int width = rotated ? data.height : data.width;
      int height = rotated ? data.width : data.height;

      for (int indexX = x; indexX < width + x; indexX++)
      {
         for (int indexY = y; indexY < height + y; indexY++)
         {
            if (IsOutOfGrid(indexX, indexY))
               return false;
            
            if (_cells[indexX, indexY] != null)
               return false;
         }
      }
      
      return true;
   }

   public PlacedItem Place(ItemData data, int x, int y, bool rotated)
   {
      PlacedItem item = new PlacedItem(data, x, y, rotated);
      for (int indexX = x; indexX < x + item.GetWidth(); indexX++)
      {
         for (int indexY = y; indexY < y + item.GetHeight(); indexY++)
         {
            _cells[indexX, indexY] = item;
         }
      }
      
      _items.Add(item);
      return item;
   }

   public void Remove(PlacedItem item)
   {
      for (int indexX = item.GetX(); indexX < item.GetX() + item.GetWidth(); indexX++)
      {
         for (int indexY = item.GetY(); indexY < item.GetY() + item.GetHeight(); indexY++)
         {
            _cells[indexX, indexY] = null;
         }
      }
      
      _items.Remove(item);
   }

   public PlacedItem GetItemAt(int x, int y)
   {
      if (IsOutOfGrid(x, y))
         return null;
      
      return _cells[x, y];
   }

   private bool IsOutOfGrid(int x, int y)
   {
      return x < 0 || x >= _width || y < 0 || y >= _height;
   }
}

public class PlacedItem
{
   private ItemData _data;
   private int _gridX;
   private int _gridY;
   private bool _rotated;

   public int GetWidth() => _rotated ? _data.height : _data.width;
   public int GetHeight() => _rotated ? _data.width :  _data.height;
   
   public int GetX() => _gridX;
   public int GetY() => _gridY;
   public bool IsRotated() => _rotated;

   public PlacedItem(ItemData data, int gridX, int gridY, bool rotated)
   {
      _data = data;
      _gridX = gridX;
      _gridY = gridY;
      _rotated = rotated;
      
   }

   public Sprite GetIcon()
   {
      return _data.icon;
   }

   public ItemData GetData()
   {
      return _data;
   }
}