using System;
using System.Collections.Generic;
using MyVrGame.Radio;
using UnityEngine;

namespace MyVrGame.Story.Tests
{
    /// <summary>
    /// Test helper: records the id of every line the father's radio starts, in order, from FatherRadio.LineStarted
    /// (review 2026-12-14: polling LinesPlayed missed same-frame lines and repeated the id after a lead-in).
    /// </summary>
    public sealed class RadioLineRecorder : MonoBehaviour
    {
        private readonly List<string> ids = new List<string>(256);
        private FatherRadio radio;
        private Action<string> onLine;

        /// <summary>Line ids in the order they started playing.</summary>
        public IReadOnlyList<string> Ids => ids;

        private void Awake()
        {
            onLine = id => ids.Add(id);
        }

        /// <summary>Starts recording the lines <paramref name="target"/> starts from now on.</summary>
        public void Watch(FatherRadio target)
        {
            Unwatch();
            radio = target;
            if (radio != null)
            {
                radio.LineStarted += onLine;
            }
        }

        private void Unwatch()
        {
            if (radio != null)
            {
                radio.LineStarted -= onLine;
            }
            radio = null;
        }

        private void OnDestroy()
        {
            Unwatch();
        }
    }
}
