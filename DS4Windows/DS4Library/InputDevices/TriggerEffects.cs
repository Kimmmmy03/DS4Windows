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
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DS4Windows.InputDevices
{
    public readonly record struct LiveTriggerEffect(byte Mode, byte P1, byte P2, byte P3)
    {
        public static LiveTriggerEffect Resistance(byte position, byte strength) => new(0x01, position, strength, 0);
        public static LiveTriggerEffect Vibration(byte frequency, byte amplitude, byte position) => new(0x06, frequency, amplitude, position);
    }

    public enum TriggerEffects : ushort
    {
        None,
        Rigid,
        Pulse,
        FullClick,
    }

    public enum TriggerId : ushort
    {
        Trigger0,
        LeftTrigger = Trigger0,
        Trigger1,
        RightTrigger = Trigger1,
    }

    public struct TriggerEffectSettings
    {
        public byte maxValue;
        public byte startValue;
    }
}
