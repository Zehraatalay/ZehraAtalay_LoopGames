using UnityEngine;

[CreateAssetMenu(menuName = "Events/Fighter Died Channel", fileName = "FighterDiedChannel")]
public sealed class FighterDiedChannel : EventChannel<FighterDeath> { }