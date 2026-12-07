using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Vampire Hunter/Chapel skills")]
public sealed class Room06CombatSkills : ScriptableObject
{
    [Serializable]
    public class Cast
    {
        public string title;
        public int damage, bp, corruption;
        public float cooldown, windup, reach;
        public Cast(string title, int damage, int bp, int corruption, float cooldown, float windup, float reach)
        {
            this.title = title;
            this.damage = damage;
            this.bp = bp;
            this.corruption = corruption;
            this.cooldown = cooldown;
            this.windup = windup;
            this.reach = reach;
        }
    }
    public Cast holyWater = new Cast("Holy Water", 28, 0, 0, 3.2f, .3f, 2.4f);
    public Cast bloodBurst = new Cast("Blood Burst", 34, 25, 12, 4.5f, 0, 7f);
    public Cast silverDash = new Cast("Silver Dash", 24, 0, 0, 2.5f, .14f, 4.2f);
    public Cast bloodMist = new Cast("Blood Mist Dash", 0, 20, 8, 0, 0, 3f);
}
