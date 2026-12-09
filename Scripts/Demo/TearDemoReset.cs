using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace TearableUI.Demo
{
    /// <summary>Demo reset: keeps hidden copies of the untorn panels and swaps fresh ones in.</summary>
    [RequireComponent(typeof(Button))]
    public class TearDemoReset : MonoBehaviour
    {
        [Tooltip("The untorn panels to restore.")]
        public TearablePanel[] panels = new TearablePanel[0];

        readonly List<GameObject> _templates = new List<GameObject>();

        void Awake() => GetComponent<Button>().onClick.AddListener(ResetPanels);

        void Start()
        {
            foreach (var p in panels.Where(p => p != null))
            {
                // copy while inactive so the copy never wakes up until it is needed
                bool was = p.gameObject.activeSelf;
                p.gameObject.SetActive(false);
                var copy = Instantiate(p.gameObject, p.transform.parent);
                p.gameObject.SetActive(was);
                copy.name = p.name;
                _templates.Add(copy);
            }
        }

        public void ResetPanels()
        {
            foreach (var p in TearablePanel.All.ToList())
                if (p != null && _templates.All(t => t != p.gameObject)) Destroy(p.gameObject);
            var fresh = new List<TearablePanel>();
            foreach (var t in _templates)
            {
                var c = Instantiate(t, t.transform.parent);
                c.name = t.name;
                c.SetActive(true);
                fresh.Add(c.GetComponent<TearablePanel>());
            }
            panels = fresh.ToArray();
        }
    }
}
