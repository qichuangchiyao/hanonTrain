using System;
using System.Linq;
using NAudio.Midi;
var path = @"E:\personal\hanonTrain\scores\hanon2.mid";
var midi = new MidiFile(path, false);
Console.WriteLine($"Tracks={midi.Tracks}");
var noteOns = midi.Events
    .SelectMany((track, trackIndex) => track.Select(ev => new { trackIndex, ev }))
    .Where(x => x.ev is NoteOnEvent noe && noe.Velocity > 0)
    .Select(x => new {
        x.trackIndex,
        Note = (NoteOnEvent)x.ev,
        x.ev.AbsoluteTime
    })
    .OrderBy(x => x.AbsoluteTime)
    .ThenBy(x => x.trackIndex)
    .ToList();
var firstTime = noteOns.First().AbsoluteTime;
Console.WriteLine($"FirstAbsoluteTime={firstTime}");
foreach (var x in noteOns.Where(x => x.AbsoluteTime == firstTime))
{
    Console.WriteLine($"track={x.trackIndex} note={x.Note.NoteNumber} name={x.Note.NoteName} velocity={x.Note.Velocity} channel={x.Note.Channel}");
}
