using Godot;
using System;

namespace MissionToMarsCommonGodot;

public partial class FieldNotification : Control, IComparable<FieldNotification> {

    // exports

    [Export] public int priority = 0;
    [Export] public float screenTime = 5.0f;

    private static long nextSequence;
    private readonly long sequence = nextSequence++;


    public int CompareTo(FieldNotification other) {
        if (other is null) return 1;

        int comparison = priority.CompareTo(other.priority);

        if (comparison != 0) return comparison;
        
        // Tie break FIFO
        return other.sequence.CompareTo(sequence);
    }
}
