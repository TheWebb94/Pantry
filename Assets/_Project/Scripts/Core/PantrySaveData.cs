using System;
using System.Collections.Generic;
using UnityEngine;

namespace RecipeGen.Core
{
    //class for defining the structure of the data for saving into a json
    [Serializable]
    public class PantrySaveData
    {
        public List<PantrySaveEntry> items = new List<PantrySaveEntry>();
    }

    [Serializable]
    public class PantrySaveEntry
    {
        public int ingredientID;
        public float quantity;
        public int unit;
    }
}
