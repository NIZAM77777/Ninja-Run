using System.Collections.Generic;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>A flat picture. Pictures are drawn back to front by how deep they stand, so nearer ones cover farther ones.</summary>
    public class Card : MonoBehaviour
    {
        public int bias;
        void Awake() { Sort(); }
        public void Sort()
        {
            var r = GetComponent<Renderer>();
            if (r != null) r.sortingOrder = Props.Order(transform.position.z, bias);
        }
    }
}
