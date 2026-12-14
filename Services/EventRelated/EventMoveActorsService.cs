using StardewModdingAPI;
using StardewModdingAPI.Utilities;
using StardewValley;
using System.Globalization;

namespace Ts_Core.Services.EventRelated
{
    /// <summary>
    /// 複数のイベントアクターを相対位置とアニメーションを保ったまま同時に移動します。
    /// 移動完了までイベントコマンドを進めず、終了・中断時は移動状態を破棄します。
    /// </summary>
    internal static class EventMoveActorsService
    {
        //----------------------------------------
        // 移動状態（分割画面ごと）
        //----------------------------------------

        // 旧来の4アクター分のpositionOffsetと同等の速度になるよう、
        // 速度1は4更新につき1ピクセル（60更新/秒の場合は15ピクセル/秒）とします。
        private const double UpdatesPerSpeedUnit = 4d;

        private sealed record ActorStart(Character Actor, float X, float Y);

        private sealed class Movement
        {
            public Event Event { get; }
            public GameLocation Location { get; }
            public int Command { get; }
            public string[] Args { get; }
            public ActorStart[] Actors { get; }
            public int X { get; }
            public int Y { get; }
            public double Distance { get; }
            public double Step { get; }
            public double Travelled;
            public long LastTick = long.MinValue;

            public Movement(Event evt, GameLocation location, string[] args,
                ActorStart[] actors, int x, int y, double speed)
            {
                Event = evt;
                Location = location;
                Command = evt.CurrentCommand;
                Args = args.ToArray();
                Actors = actors;
                X = x;
                Y = y;
                Distance = Math.Sqrt((double)x * x + (double)y * y);
                Step = speed / UpdatesPerSpeedUnit;
            }
        }

        private static readonly PerScreen<Movement?> Active = new();
        private static IMonitor monitor = null!;

        //----------------------------------------
        // 初期化
        //----------------------------------------

        public static void Initialize(IModHelper helper, IMonitor log)
        {
            monitor = log;
            Event.RegisterCommand("TsCoreMoveActors", MoveActors);
            helper.Events.GameLoop.UpdateTicked += (_, _) => ClearInactiveMovement();
            helper.Events.GameLoop.ReturnedToTitle += (_, _) => Active.Value = null;
        }

        //----------------------------------------
        // イベントコマンド
        //----------------------------------------

        /// <summary>
        /// TsCoreMoveActors X移動量 Y移動量 速度 アクター名...
        /// 位置のみを更新し、歩行・向き・スプライトのアニメーションには触れません。
        /// </summary>
        private static void MoveActors(Event evt, string[] args, EventContext context)
        {
            try
            {
                var movement = Active.Value;
                if (movement == null || !ReferenceEquals(movement.Event, evt)
                    || !ReferenceEquals(movement.Location, context.Location)
                    || movement.Command != evt.CurrentCommand || !movement.Args.SequenceEqual(args))
                {
                    Active.Value = null;
                    movement = CreateMovement(evt, args, context);
                    if (movement == null || movement.Distance == 0d)
                    {
                        Finish(evt);
                        return;
                    }

                    Active.Value = movement;
                }

                // 他のイベントコマンド等が同じ更新内で再実行しても二重に移動しないようにします。
                if (movement.LastTick == Game1.ticks)
                    return;
                movement.LastTick = Game1.ticks;

                double next = Math.Min(movement.Distance, movement.Travelled + movement.Step);
                if (next <= movement.Travelled)
                {
                    monitor.Log("TsCoreMoveActors: speed is too small to advance the movement.", LogLevel.Warn);
                    Finish(evt);
                    return;
                }

                movement.Travelled = next;
                double progress = next / movement.Distance;

                // 全員に同じ移動量を適用します。開始位置から求めることで丸め誤差の蓄積を防ぎ、
                // 最終更新では指定された移動距離に一致させます。
                foreach (var actor in movement.Actors)
                {
                    actor.Actor.position.X = (float)(actor.X + movement.X * progress);
                    actor.Actor.position.Y = (float)(actor.Y + movement.Y * progress);
                }

                if (next >= movement.Distance)
                    Finish(evt);
            }
            catch (Exception ex)
            {
                monitor.Log($"TsCoreMoveActors failed: {ex}", LogLevel.Error);
                Finish(evt);
            }
        }

        /// <summary>
        /// 全対象を先に解決し、入力不正時は一部だけを移動させずにコマンドを終了します。
        /// farmer / farmer番号の解決とNPC名検索はバニラのpositionOffsetと同じAPIを使用します。
        /// </summary>
        private static Movement? CreateMovement(Event evt, string[] args, EventContext context)
        {
            if (args.Length < 5
                || !int.TryParse(args[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int x)
                || !int.TryParse(args[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int y)
                || !double.TryParse(args[3], NumberStyles.Float, CultureInfo.InvariantCulture, out double speed)
                || !double.IsFinite(speed) || speed < 0.001d)
            {
                monitor.Log("TsCoreMoveActors: expected integer X and Y offsets, speed >= 0.001, and one or more actor names.", LogLevel.Warn);
                return null;
            }

            var actors = new List<ActorStart>();
            var seen = new HashSet<Character>(ReferenceEqualityComparer.Instance);
            for (int i = 4; i < args.Length; i++)
            {
                Character? actor = evt.IsFarmerActorId(args[i], out int farmerNumber)
                    ? evt.GetFarmerActor(farmerNumber)
                    : evt.getActorByName(args[i], false);
                if (actor == null)
                {
                    monitor.Log($"TsCoreMoveActors: actor '{args[i]}' was not found.", LogLevel.Warn);
                    return null;
                }

                // 同じアクターが複数回指定されても一度だけ移動します。
                if (seen.Add(actor))
                    actors.Add(new ActorStart(actor, actor.position.X, actor.position.Y));
            }

            return new Movement(evt, context.Location, args, actors.ToArray(), x, y, speed);
        }

        //----------------------------------------
        // 完了・中断
        //----------------------------------------

        private static void Finish(Event evt)
        {
            Active.Value = null;
            evt.CurrentCommand++;
        }

        /// <summary>
        /// スキップやイベントの中断・切り替えで残った状態を破棄します。
        /// 更新イベントからアクターを移動しないため、終了済みイベントへの移動は発生しません。
        /// </summary>
        private static void ClearInactiveMovement()
        {
            if (Active.Value is Movement movement
                && (!Game1.eventUp || !ReferenceEquals(Game1.CurrentEvent, movement.Event)
                    || !ReferenceEquals(Game1.currentLocation, movement.Location)
                    || movement.Command != movement.Event.CurrentCommand))
            {
                Active.Value = null;
            }
        }
    }
}
