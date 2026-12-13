/*
DS4Windows
Copyright (C) 2023  Travis Nickles

This program is free software: you can redistribute it and/or modify
it under the terms of the GNU General Public License as published by
the Free Software Foundation, either version 3 of the License, or
(at your option) any later version.

This program is distributed in the hope that it will be useful,
but WITHOUT ANY WARRANTY; without even the implied warranty of
MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
GNU General Public License for more details.

You should have received a copy of the GNU General Public License
along with this program.  If not, see <https://www.gnu.org/licenses/>.
*/

using System;
using System.Buffers.Binary;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using DS4Windows.InputDevices;

namespace DS4Windows
{
    public readonly record struct ForzaPacket(bool IsRaceOn, float MaxSlip, float Speed, byte Accel, byte Brake, byte Gear)
    {
        public static bool TryParse(ReadOnlySpan<byte> data, out ForzaPacket packet)
        {
            packet = default;
            if (data.Length != 324) return false;
            float maxSlip = 0;
            for (int offset = 84; offset <= 96; offset += 4)
            {
                float slip = BinaryPrimitives.ReadSingleLittleEndian(data.Slice(offset, 4));
                if (!float.IsFinite(slip)) return false;
                maxSlip = Math.Max(maxSlip, Math.Abs(slip));
            }
            float speed = BinaryPrimitives.ReadSingleLittleEndian(data.Slice(256, 4));
            if (!float.IsFinite(speed)) return false;
            packet = new ForzaPacket(BinaryPrimitives.ReadInt32LittleEndian(data) != 0,
                maxSlip, speed, data[315], data[316], data[319]);
            return true;
        }
    }

    public class ForzaTriggerMapper
    {
        public const int GearKickDurationMs = 90;
        public const byte GearKickFrequency = 30;
        public const byte GearKickAmplitude = 180;
        public const byte WheelspinFrequency = 35;
        public const byte LockedWheelFrequency = 20;
        public const int AccelThreshold = 25;
        public const int BrakeThreshold = 40;
        public const float SpeedThreshold = 3;
        public const float StandstillSpeed = 1;
        public const float SlipThreshold = 1;
        public const float MaxEffectSlip = 3;
        public const int MinimumAmplitude = 40;
        public const int MaximumAmplitude = 200;
        public const int EffectStep = 16;
        public const byte ThrottleResistancePosition = 40;
        public const byte BrakeResistancePosition = 20;
        public const byte BaseResistance = 30;
        public const int BrakeResistanceRange = 150;
        private byte? lastGear;
        private long gearKickUntil = long.MinValue;

        public bool TryMap(in ForzaPacket packet, long nowMs, out LiveTriggerEffect l2, out LiveTriggerEffect r2)
        {
            l2 = r2 = default;
            if (!packet.IsRaceOn)
            {
                lastGear = null;
                gearKickUntil = long.MinValue;
                return false;
            }
            if (packet.Gear != 11)
            {
                if (lastGear.HasValue && lastGear.Value != packet.Gear)
                    gearKickUntil = nowMs + GearKickDurationMs;
                lastGear = packet.Gear;
            }
            byte amplitude = (byte)((int)(MinimumAmplitude + (MaximumAmplitude - MinimumAmplitude) *
                Math.Clamp((packet.MaxSlip - SlipThreshold) / (MaxEffectSlip - SlipThreshold), 0, 1)) / EffectStep * EffectStep);
            bool standstill = Math.Abs(packet.Speed) < StandstillSpeed;
            r2 = nowMs < gearKickUntil
                ? LiveTriggerEffect.Vibration(GearKickFrequency, GearKickAmplitude, 0)
                : packet.Accel > AccelThreshold && packet.MaxSlip > SlipThreshold
                    ? LiveTriggerEffect.Vibration(WheelspinFrequency, amplitude, 0)
                    : standstill ? default : LiveTriggerEffect.Resistance(ThrottleResistancePosition, BaseResistance);
            l2 = packet.Brake > BrakeThreshold && packet.Speed > SpeedThreshold && packet.MaxSlip > SlipThreshold
                ? LiveTriggerEffect.Vibration(LockedWheelFrequency, amplitude, 0)
                : standstill ? default : LiveTriggerEffect.Resistance(BrakeResistancePosition,
                    (byte)((BaseResistance + BrakeResistanceRange * packet.Brake / 255) / EffectStep * EffectStep));
            return true;
        }
    }

    public class ForzaTriggerListener : IDisposable
    {
        public const int ApplyIntervalMs = 33;
        public const int SilenceTimeoutMs = 1000;
        // Resend unchanged effects so a controller connected while driving gets them too
        public const int ResendIntervalMs = 1000;
        private readonly UdpClient socket;
        private readonly CancellationTokenSource cancellation = new();
        private readonly Action<LiveTriggerEffect, LiveTriggerEffect> apply;
        private readonly Action release;
        private readonly Action firstData;
        private readonly Task receiveTask;
        private int disposed;
        private bool active;

        public ForzaTriggerListener(int port, Action<LiveTriggerEffect, LiveTriggerEffect> apply, Action release, Action firstData = null)
        {
            this.apply = apply;
            this.release = release;
            this.firstData = firstData;
            socket = new UdpClient(new IPEndPoint(IPAddress.Loopback, port));
            receiveTask = Task.Run(Receive);
        }

        private void Release()
        {
            if (!active) return;
            active = false;
            try { release(); } catch { }
        }

        private async Task Receive()
        {
            var mapper = new ForzaTriggerMapper();
            var clock = Stopwatch.StartNew();
            bool receivedData = false;
            long lastValid = 0;
            long lastApply = -ApplyIntervalMs;
            LiveTriggerEffect previousL2 = default, previousR2 = default;
            try
            {
                while (!cancellation.IsCancellationRequested)
                {
                    using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation.Token);
                    timeout.CancelAfter(active ? (int)Math.Clamp(SilenceTimeoutMs - (clock.ElapsedMilliseconds - lastValid), 1, SilenceTimeoutMs) : SilenceTimeoutMs);
                    try
                    {
                        UdpReceiveResult result = await socket.ReceiveAsync(timeout.Token).ConfigureAwait(false);
                        long now = clock.ElapsedMilliseconds;
                        if (ForzaPacket.TryParse(result.Buffer, out ForzaPacket packet))
                        {
                            if (!receivedData)
                            {
                                receivedData = true;
                                try { firstData?.Invoke(); } catch { }
                            }
                            lastValid = now;
                            if (!mapper.TryMap(packet, now, out LiveTriggerEffect l2, out LiveTriggerEffect r2))
                                Release();
                            else if ((!active || l2 != previousL2 || r2 != previousR2 || now - lastApply >= ResendIntervalMs) && now - lastApply >= ApplyIntervalMs)
                            {
                                active = true;
                                try { apply(l2, r2); } catch { }
                                previousL2 = l2;
                                previousR2 = r2;
                                lastApply = now;
                            }
                        }
                    }
                    catch (OperationCanceledException) when (!cancellation.IsCancellationRequested) { }
                    catch (SocketException ex) when (ex.SocketErrorCode == SocketError.ConnectionReset) { }
                    if (clock.ElapsedMilliseconds - lastValid >= SilenceTimeoutMs)
                    {
                        Release();
                        mapper = new ForzaTriggerMapper();
                    }
                }
            }
            catch { }
            finally { Release(); }
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref disposed, 1) != 0) return;
            cancellation.Cancel();
            socket.Dispose();
            try { receiveTask.Wait(500); } catch { }
        }
    }
}
