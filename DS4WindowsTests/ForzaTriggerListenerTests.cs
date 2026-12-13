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
using System.Net;
using System.Net.Sockets;
using System.Threading;
using DS4Windows;
using DS4Windows.InputDevices;

namespace DS4WindowsTests
{
    [TestClass]
    public class ForzaTriggerListenerTests
    {
        private static byte[] PacketBytes()
        {
            byte[] data = new byte[324];
            BinaryPrimitives.WriteInt32LittleEndian(data, 1);
            BinaryPrimitives.WriteSingleLittleEndian(data.AsSpan(84), -2.5f);
            BinaryPrimitives.WriteSingleLittleEndian(data.AsSpan(88), 1.5f);
            BinaryPrimitives.WriteSingleLittleEndian(data.AsSpan(256), 12.5f);
            data[315] = 200;
            data[316] = 100;
            data[319] = 3;
            return data;
        }

        [TestMethod]
        public void WatcherReportsOnlyRunningStateChanges()
        {
            bool running = false;
            int starts = 0, stops = 0;
            using var watcher = new ForzaGameWatcher(() => running);
            watcher.Started += () => starts++;
            watcher.Stopped += () => stops++;
            watcher.Check();
            watcher.Check();
            running = true;
            watcher.Check();
            watcher.Check();
            Assert.AreEqual(1, starts);
            Assert.AreEqual(0, stops);
            running = false;
            watcher.Check();
            watcher.Check();
            Assert.AreEqual(1, starts);
            Assert.AreEqual(1, stops);
            watcher.Dispose();
            running = true;
            watcher.Check();
            Assert.AreEqual(1, starts);
        }

        [TestMethod]
        public void FirstDataCallbackFiresOnceForValidPackets()
        {
            int port;
            using (var probe = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0)))
                port = ((IPEndPoint)probe.Client.LocalEndPoint).Port;
            int firstDataCount = 0;
            using var received = new ManualResetEventSlim();
            using var listener = new ForzaTriggerListener(port,
                (l2, r2) => received.Set(), () => { },
                () => Interlocked.Increment(ref firstDataCount));
            using var sender = new UdpClient();
            var endpoint = new IPEndPoint(IPAddress.Loopback, port);
            sender.Send(new byte[10], 10, endpoint);
            byte[] data = PacketBytes();
            sender.Send(data, data.Length, endpoint);
            Assert.IsTrue(received.Wait(2000));
            Assert.AreEqual(1, firstDataCount);
            received.Reset();
            data[315] = 0;
            for (int i = 0; i < 20 && !received.IsSet; i++)
            {
                sender.Send(data, data.Length, endpoint);
                received.Wait(50);
            }
            Assert.IsTrue(received.IsSet);
            listener.Dispose();
            Assert.AreEqual(1, firstDataCount);
        }

        [TestMethod]
        public void ParsePacketAndRejectInvalidData()
        {
            byte[] data = PacketBytes();
            Assert.IsTrue(ForzaPacket.TryParse(data, out var packet));
            Assert.AreEqual(new ForzaPacket(true, 2.5f, 12.5f, 200, 100, 3), packet);
            Assert.IsFalse(ForzaPacket.TryParse(data.AsSpan(1), out _));
            Assert.IsFalse(ForzaPacket.TryParse(new byte[325], out _));
            BinaryPrimitives.WriteSingleLittleEndian(data.AsSpan(92), float.NaN);
            Assert.IsFalse(ForzaPacket.TryParse(data, out _));
            BinaryPrimitives.WriteSingleLittleEndian(data.AsSpan(92), float.PositiveInfinity);
            Assert.IsFalse(ForzaPacket.TryParse(data, out _));
        }

        [TestMethod]
        public void NormalDrivingAndWheelspin()
        {
            var mapper = new ForzaTriggerMapper();
            Assert.IsTrue(mapper.TryMap(new ForzaPacket(true, 0, 20, 100, 0, 2), 0, out var l2, out var r2));
            Assert.AreEqual(LiveTriggerEffect.Resistance(20, 16), l2);
            Assert.AreEqual(LiveTriggerEffect.Resistance(40, 30), r2);
            mapper.TryMap(new ForzaPacket(true, 2, 20, 100, 0, 2), 1, out _, out r2);
            Assert.AreEqual(LiveTriggerEffect.Vibration(35, 112, 0), r2);
            mapper.TryMap(new ForzaPacket(true, 5, 20, 100, 0, 2), 2, out _, out r2);
            Assert.AreEqual(LiveTriggerEffect.Vibration(35, 192, 0), r2);
        }

        [TestMethod]
        public void BrakeStrengthAndLockedWheels()
        {
            var mapper = new ForzaTriggerMapper();
            mapper.TryMap(new ForzaPacket(true, 0, 20, 0, 0, 2), 0, out var released, out _);
            mapper.TryMap(new ForzaPacket(true, 0, 20, 0, 128, 2), 1, out var partial, out _);
            mapper.TryMap(new ForzaPacket(true, 0, 20, 0, 255, 2), 2, out var full, out _);
            Assert.IsTrue(released.P2 < partial.P2 && partial.P2 < full.P2);
            Assert.AreEqual(LiveTriggerEffect.Resistance(20, 176), full);
            mapper.TryMap(new ForzaPacket(true, 2, 20, 0, 255, 2), 3, out var locked, out _);
            Assert.AreEqual(LiveTriggerEffect.Vibration(20, 112, 0), locked);
            mapper.TryMap(new ForzaPacket(true, 2, 3, 0, 255, 2), 4, out var stopped, out _);
            Assert.AreEqual(full, stopped);
        }

        [TestMethod]
        public void StandstillHasNoResistance()
        {
            var mapper = new ForzaTriggerMapper();
            mapper.TryMap(new ForzaPacket(true, 0, 0, 0, 0, 1), 0, out var l2, out var r2);
            Assert.AreEqual(default, l2);
            Assert.AreEqual(default, r2);
            mapper.TryMap(new ForzaPacket(true, 0, 0.9f, 255, 255, 1), 1, out l2, out r2);
            Assert.AreEqual(default, l2);
            Assert.AreEqual(default, r2);
            mapper.TryMap(new ForzaPacket(true, 2, 0, 255, 0, 1), 2, out _, out r2);
            Assert.AreEqual(LiveTriggerEffect.Vibration(35, 112, 0), r2);
            mapper.TryMap(new ForzaPacket(true, 0, 1, 100, 0, 1), 3, out l2, out r2);
            Assert.AreEqual(LiveTriggerEffect.Resistance(20, 16), l2);
            Assert.AreEqual(LiveTriggerEffect.Resistance(40, 30), r2);
        }

        [TestMethod]
        public void GearKickIgnoresNeutralAndResetsWhenRaceStops()
        {
            var mapper = new ForzaTriggerMapper();
            var packet = new ForzaPacket(true, 0, 20, 100, 0, 2);
            mapper.TryMap(packet, 0, out _, out var r2);
            Assert.AreEqual(LiveTriggerEffect.Resistance(40, 30), r2);
            mapper.TryMap(packet with { Gear = 11 }, 10, out _, out r2);
            Assert.AreEqual(LiveTriggerEffect.Resistance(40, 30), r2);
            mapper.TryMap(packet, 20, out _, out r2);
            Assert.AreEqual(LiveTriggerEffect.Resistance(40, 30), r2);
            mapper.TryMap(packet with { Gear = 3 }, 30, out _, out r2);
            Assert.AreEqual(LiveTriggerEffect.Vibration(30, 180, 0), r2);
            mapper.TryMap(packet with { Gear = 11 }, 119, out _, out r2);
            Assert.AreEqual(LiveTriggerEffect.Vibration(30, 180, 0), r2);
            mapper.TryMap(packet with { Gear = 3 }, 120, out _, out r2);
            Assert.AreEqual(LiveTriggerEffect.Resistance(40, 30), r2);
            Assert.IsFalse(mapper.TryMap(packet with { IsRaceOn = false }, 130, out _, out _));
            mapper.TryMap(packet with { Gear = 5 }, 140, out _, out r2);
            Assert.AreEqual(LiveTriggerEffect.Resistance(40, 30), r2);
        }

        [TestMethod]
        public void ListenerAppliesAndReleasesAfterSilence()
        {
            int port;
            using (var probe = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0)))
                port = ((IPEndPoint)probe.Client.LocalEndPoint).Port;
            using var applied = new ManualResetEventSlim();
            using var released = new ManualResetEventSlim();
            int applyCount = 0, releaseCount = 0;
            using var listener = new ForzaTriggerListener(port,
                (l2, r2) => { Interlocked.Increment(ref applyCount); applied.Set(); },
                () => { Interlocked.Increment(ref releaseCount); released.Set(); });
            using var sender = new UdpClient();
            byte[] data = PacketBytes();
            sender.Send(data, data.Length, new IPEndPoint(IPAddress.Loopback, port));
            Assert.IsTrue(applied.Wait(2000));
            Assert.IsTrue(released.Wait(3000));
            listener.Dispose();
            Assert.AreEqual(1, applyCount);
            Assert.AreEqual(1, releaseCount);
        }

        [TestMethod]
        public void UnchangedEffectIsSentAgain()
        {
            int port;
            using (var probe = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0)))
                port = ((IPEndPoint)probe.Client.LocalEndPoint).Port;
            int applyCount = 0;
            using var listener = new ForzaTriggerListener(port,
                (l2, r2) => Interlocked.Increment(ref applyCount), () => { });
            using var sender = new UdpClient();
            byte[] data = PacketBytes();
            for (int i = 0; i < 100 && Volatile.Read(ref applyCount) < 2; i++)
            {
                sender.Send(data, data.Length, new IPEndPoint(IPAddress.Loopback, port));
                Thread.Sleep(50);
            }
            Assert.AreEqual(2, applyCount);
        }
    }
}
