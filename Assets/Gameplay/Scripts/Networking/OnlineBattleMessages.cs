using System;
using FishNet.Broadcast;
using UnityEngine;

namespace PirateGame.Gameplay
{
    [Flags]
    internal enum BattleButtons : byte
    {
        None = 0, Action = 1, Cancel = 2, Upgrade = 4, Left = 8, Right = 16
    }

    internal struct BattleControls
    {
        public BattleButtons Pressed;
        public Vector2 Aim;
        public bool CancelHeld;
        public bool Has(BattleButtons button) => (Pressed & button) != 0;
    }

    public struct BattleInputAction : IBroadcast
    {
        public string Match;
        public uint Sequence;
        public byte Button;
    }

    public struct BattleInputHeld : IBroadcast
    {
        public string Match;
        public uint Sequence;
        public sbyte X, Y;
        public bool Cancel;
    }

    public struct BattleHintView
    {
        public string Key, Label;
        public int Cost;
        public bool Available;
    }

    public struct BattleSeatView : IBroadcast
    {
        public string Match;
        public uint Sequence;
        public int Focus, Gold;
        public float Income, SellProgress;
        public byte Slot, HintCount;
        public bool Shop, Carry, Dock;
        public BattleHintView First, Second, Third;
    }

    public struct BattleBuildingCreated : IBroadcast
    {
        public string Match;
        public int Id, Slot, TerrainSequence, Deposit;
        public byte Team;
        public Vector3 Position;
        public Quaternion Rotation;
    }

    public struct BattleDepositView : IBroadcast
    {
        public string Match;
        public int Deposit, TerrainSequence, Camp, TerrainId, ComponentId, TerrainRevision;
        public uint Sequence;
        public Vector2 Position;
        public float Angle;
        public Terrain.DepositPhase Phase;
    }

    public struct BattleBuildingVisual : IBroadcast
    {
        public string Match;
        public int Id, Health, MaxHealth, Level, TerrainSequence;
        public uint Sequence, Revision;
        public float Construction, Radius, Aim, Power, Cooldown, CooldownDuration, ShieldAngle;
        public byte ShieldMask, LayerGeneration;
    }

    public enum BattleShotPhase : byte { Spawn, ShieldPause, Impact, Retire, Motion, BuildingImpact }

    public struct BattleShotView : IBroadcast
    {
        public string Match;
        public int Id;
        public uint Sequence, Revision;
        public Vector2 Position, Velocity, Gravity;
        public byte Team, Level;
        public BattleShotPhase Phase;
        public float Pause, Effect;
    }

    public struct BattleMinePayment : IBroadcast
    {
        public string Match;
        public int Gold;
        public Vector3 Origin;
    }

    public struct BattleOutcomeView : IBroadcast
    {
        public string Match;
        public byte Winner;
        public int BlueHealth, RedHealth;
    }

    public struct BattleShipView : IBroadcast
    {
        public string Match;
        public int BlueHealth, RedHealth;
    }

    public struct BattlePilotView : IBroadcast
    {
        public string Match;
        public bool Carry, Dock, ShipDock, FacingRight, Shop;
        public byte Team, Slot;
    }

    internal sealed class BattleInputBuffer
    {
        const float HeldTimeout = .35f;
        const float MinActionInterval = .045f;
        uint actionSequence, heldSequence;
        BattleButtons pending;
        Vector2 aim;
        bool cancelHeld;
        float heldAt = float.NegativeInfinity;
        float actionAt = float.NegativeInfinity;

        internal bool OfferAction(uint number, byte button, float now)
        {
            if (number <= actionSequence || button == 0 || button > (byte)BattleButtons.Right ||
                (button & (button - 1)) != 0) return false;
            actionSequence = number;
            if (now - actionAt < MinActionInterval || pending != BattleButtons.None) return false;
            actionAt = now;
            pending = (BattleButtons)button;
            if (pending == BattleButtons.Cancel) { cancelHeld = true; heldAt = now; }
            return true;
        }

        internal bool OfferHeld(uint number, int x, int y, bool cancel, float now)
        {
            if (number <= heldSequence || x < -1 || x > 1 || y < -1 || y > 1) return false;
            heldSequence = number;
            aim = new Vector2(x,y);
            cancelHeld = cancel;
            heldAt = now;
            return true;
        }

        internal BattleControls Take(float now)
        {
            bool fresh = now - heldAt <= HeldTimeout;
            var sample = new BattleControls { Pressed = pending, Aim = fresh ? aim : Vector2.zero,
                CancelHeld = fresh && cancelHeld };
            pending = BattleButtons.None;
            return sample;
        }
    }
}
