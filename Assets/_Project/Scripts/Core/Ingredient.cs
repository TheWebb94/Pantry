using UnityEngine;
using System.Collections.Generic;

namespace RecipeGen.Core
{
    
    public class Ingredient
    {
        public int ID { get;}
        public string Key { get;}
        public string Name { get; }
        public string Category { get; }
        public IReadOnlyCollection<int> Compounds => compounds; 

        private readonly HashSet<int> compounds; //hashset used for compoound data storage for efficient lookups - O(1) time complexity

        //constructor for setting values on creation of ingredient 
        public Ingredient(int id, string key, string name, string category, IEnumerable<int> compoundIds)
        {
            this.ID = id;
            this.Key = key;
            this.Name = name;
            this.Category = category;
            
            compounds = new HashSet<int>(compoundIds);
        }
        
     /// <summary>
     /// returns true if the ingredients has the paramters compound id stored against it
     /// </summary>
     /// <param name="compoundId"></param>
     /// <returns></returns>
        public bool HasCompound(int compoundId)
        {
            return compounds.Contains(compoundId);
        }
        
        //override of native string method so when debugging I can call 'writeline(ingredient)' for info
        public override string ToString()
        {
            return $"{Name}: ({Category}, {compounds.Count} compounds)";
        }
    }
}