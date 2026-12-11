using System;
using UnityEngine;

namespace MyVrGame.Controls
{
    /// <summary>
    /// Runtime anchor asset: the <see cref="InputGateway"/> on the rig in the persistent scene registers here, gameplay
    /// in the loaded content scene (the paddle grip) reads it (cross-scene reference without Find or singletons).
    /// </summary>
    [CreateAssetMenu(menuName = "MyVrGame/Anchors/Input Gateway Anchor", fileName = "InputGatewayAnchor")]
    public sealed class InputGatewayAnchor : ScriptableObject
    {
        [NonSerialized] private InputGateway gateway;

        /// <summary>The current gateway, or null.</summary>
        public InputGateway Gateway => gateway;

        /// <summary>Register <paramref name="value"/> as the current gateway.</summary>
        public void Set(InputGateway value)
        {
            gateway = value;
        }

        /// <summary>Clear the gateway if it is still <paramref name="value"/>.</summary>
        public void Clear(InputGateway value)
        {
            if (gateway == value)
            {
                gateway = null;
            }
        }
    }
}
