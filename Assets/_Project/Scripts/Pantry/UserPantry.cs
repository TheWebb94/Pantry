using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using RecipeGen.Core;
using UnityEngine;

namespace RecipeGen.Core
{
    //define a pantryy item that stores a quantity against the ingredient
    public class PantryItem
    {
        public Ingredient Ingredient { get; }
        public float Quantity { get; set; }
        public Unit Unit { get; internal set; }
    
        public PantryItem(Ingredient ingredient, float quantity,  Unit unit)
        {
            Ingredient = ingredient;
            Quantity = quantity;
            Unit = unit;
        }
    }
    
    public enum Unit
    {
        Gram = 0,
        Millilitre = 1,
        Portion = 2
    }
    public sealed class UserPantry : MonoBehaviour
    {
        
        private readonly Dictionary<int, PantryItem> items = new Dictionary<int, PantryItem>();
        public event Action Changed; //action we invoke whenever a change is made to the items we need to show
        public IReadOnlyCollection<PantryItem> Items => items.Values;
        public IEnumerable<Ingredient> Ingredients => items.Values.Select(i => i.Ingredient);
        public int Count => items.Count;
        
        public bool Contains(Ingredient ingredient) => items.ContainsKey(ingredient.ID);
    
        public void AddIngredient(Ingredient ingredient, float quantity, Unit unit)
        {
            if (ingredient == null)  return;
            if (quantity <= 0) return;
            
            if (items.TryGetValue(ingredient.ID, out var existing))
            {
                if (existing.Unit != unit)
                    throw new InvalidOperationException(
                        $"{ingredient.Name} is stored in {existing.Unit}, not {unit}.");

                existing.Quantity += quantity;
            }
            else
            {
                items[ingredient.ID] = new PantryItem(ingredient, quantity, unit);
            }
            
            Changed?.Invoke();
        }
        
        //update qty of ingredient
        public void SetAmount(Ingredient ingredient, float quantity, Unit unit)
        {
            if (ingredient == null) throw new ArgumentNullException(nameof(ingredient));
            if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be above zero.");
            if (!items.TryGetValue(ingredient.ID, out var item))
                throw new InvalidOperationException($"{ingredient.Name} is not in the pantry.");

            item.Quantity = quantity;
            item.Unit = unit;
            Changed?.Invoke();
        }
    
        public bool RemoveIngredient(Ingredient ingredient)
        {
            if (ingredient == null || !items.Remove(ingredient.ID)) return false;
            
            Changed?.Invoke();
            return true;
        }

        public PantrySaveData ToSaveData()
        {
            var data = new PantrySaveData(); //create a new savedata memory allocation

            //for each ingredient in pantry, write an item to the savedata file
            foreach (var item in items.Values.OrderBy(i => i.Ingredient.ID))
            {
                data.items.Add(new PantrySaveEntry
                {
                    ingredientID = item.Ingredient.ID, //we only store ingredient id, qty, and unit here - it doesnt need to know about compounds 
                    quantity = item.Quantity,
                    unit = (int)item.Unit,
                });
            }
            return data;
        }

        public List<int> LoadFrom(PantrySaveData data, IngredientDatabase database)
        {
            items.Clear();
            var skipped = new List<int>(); //list of ingredients failed to load

            if (data?.items != null) //checks that savedata exists
            {
                foreach (var entry in data.items)
                {
                    bool valid = database.TryGetById(entry.ingredientID, out var ingredient) // checks the ingredient is still supported
                        && entry.quantity > 0 //check the quantity is valid
                        && Enum.IsDefined(typeof(Unit), entry.unit) //checks the saved unit can be stored against
                        && !items.ContainsKey(entry.ingredientID); //prevents adding duplicate entries
                    
                    if(!valid)
                    {
                        skipped.Add(entry.ingredientID);
                        continue;
                    }
                    
                    items[ingredient.ID] = new PantryItem(ingredient, entry.quantity, (Unit)entry.unit); //now we have validated the data, create the pantry item and add to inventory
                }
            }
            
            Changed?.Invoke();
            return skipped;
        }

        //empty the user pantry
        public void Clear()
        {
            if (items.Count == 0) return;
            items.Clear();
            Changed?.Invoke();
        }
    }
}
