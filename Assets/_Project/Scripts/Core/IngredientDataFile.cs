using System;
using UnityEngine;

namespace RecipeGen.Core
{
    //structure of the ingredient file
    [Serializable]
    public class IngredientDataFile
    {
        public string source;
        public int minCompounds;
        public IngredientRecord[] ingredients;
        public CompoundRecord[] compounds;
    }
    
    //ingredients in the json are stored with a mathcing structure - this maps them onto variables we can use
    [Serializable]
    public class IngredientRecord
    {
        public int id;
        public string key;
        public string name;
        public string category;
        public int[] compoundIds;
    }
 
    //as above
    [Serializable]
    public class CompoundRecord
    {
        public int id;
        public string name;
    }
}
