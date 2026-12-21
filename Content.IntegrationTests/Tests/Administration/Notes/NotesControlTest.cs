using System.Linq;
using Content.Client._Sunrise.Administration.UI.Bwoink;
using Content.Client.Administration.UI.CustomControls;
using Content.Client.Administration.UI.Notes;
using Content.Client.UserInterface.Controls;
using Content.Client.UserInterface.Systems.MenuBar.Widgets;
using Content.IntegrationTests.Tests.Interaction;
using Content.Shared.Database;
using Robust.Shared.Utility;

namespace Content.IntegrationTests.Tests.Administration.Notes;

/// <summary>
/// Test that the admin notes UI can be used to add a new note.
/// </summary>
public sealed class NotesControlTest : InteractionTest
{
    public override PoolSettings PoolSettings => new() { Connected = true, Dirty = true, AdminLogsEnabled = true, DummyTicker = false };

    [Test]
    public async Task TestNotesControl()
    {
        // Click the ahelp button in the menu bar
        await ClickWidgetControl<GameTopMenuBar, MenuButton>(nameof(GameTopMenuBar.AHelpButton));
        // Fish-start - форк открывает SunriseBwoinkWindow, а не устаревший BwoinkWindow
        await RunTicks(5);
        var bwoink = GetWindow<SunriseBwoinkWindow>();

        var players = bwoink.Bwoink.ChannelSelector.PlayerListContainer;

        var entry = players.Data.Cast<PlayerListData>().Single(x => x.Info.SessionId == ServerSession.UserId);
        await Client.WaitPost(() => players.Select(entry));
        await RunTicks(2);
        Assert.That(bwoink.Bwoink.Notes.Visible, Is.True, "Кнопка заметок должна быть доступна администратору.");
        Assert.That(bwoink.Bwoink.Notes.Disabled, Is.False, "Кнопка заметок должна включаться после выбора игрока.");

        await ClickControl(bwoink.Bwoink.Notes);
        // Fish-end
        var noteCtrl = GetWindow<AdminNotesWindow>().Notes;
        Assert.That(noteCtrl.Notes.ChildCount, Is.EqualTo(0));

        // Add a new note
        await ClickControl(noteCtrl.NewNoteButton);
        var addNoteWindow = GetWindow<NoteEdit>();
        var msg = $"note: {Guid.NewGuid()}";
        await Client.WaitPost(() => addNoteWindow.NoteTextEdit.TextRope = new Rope.Leaf(msg));
        addNoteWindow.NoteSeverity = NoteSeverity.None;

        // Have to click submit twice for confirmation?
        await ClickControl(addNoteWindow.SubmitButton);
        await ClickControl(addNoteWindow.SubmitButton);

        // Check that the new note exists
        await RunTicks(5);
        Assert.That(noteCtrl.Notes.ChildCount, Is.EqualTo(1));
        var note = (AdminNotesLine)noteCtrl.Notes.Children[0];
        Assert.That(note.Note.Message, Is.EqualTo(msg));
    }
}
