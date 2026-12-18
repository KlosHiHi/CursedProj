using Microsoft.AspNetCore.Mvc;
using OxideClassLibrary.DTOs;
using OxideWebApi.Services;

[Route("api/[controller]")]
[ApiController]
public class NotesController(INotesService service) : ControllerBase
{
    private readonly INotesService _notesService = service;

    //[Authorize]
    [HttpGet("Active/userid={userid}")]
    public async Task<ActionResult<IEnumerable<NoteDto>>> GetActiveNotes(Guid? userid)
    {
        var activeNotes = await _notesService.GetActiveNotesAsync(userid);

        return Ok(activeNotes);
    }

    //[Authorize]
    [HttpGet("Archive/userid={userid}")]
    public async Task<ActionResult<IEnumerable<NoteDto>>> GetArchiveNotes(Guid? userid)
    {
        var archiveNotes = await _notesService.GetArchiveNotesAsync(userid);

        return Ok(archiveNotes);
    }

    //[Authorize]
    [HttpGet("Trash/userid={userid}")]
    public async Task<ActionResult<IEnumerable<NoteDto>>> GetTrashNotes(Guid? userid)
    {
        var trashNotes = await _notesService.GetTrashNotesAsync(userid);

        return Ok(trashNotes);
    }

    //[Authorize]
    [HttpGet("userid={userid}&noteid={noteid}")]
    public async Task<ActionResult<NoteDto>> GetNote(Guid? userid, Guid? noteid)
    {
        var note = await _notesService.GetNoteAsync(userid, noteid);

        return note is null ? NotFound() : Ok(note);
    }

    //[Authorize]
    [HttpPut("Title/noteid={noteid}")]
    public async Task<IActionResult> PutNoteTitle(Guid? noteid, [FromBody] string title)
    {
        var result = await _notesService.PutNoteAsync(noteid, title, NoteChangeType.Title);

        return ProcessResponce(result);
    }

    //[Authorize]
    [HttpPut("Content/noteid={noteid}")]
    public async Task<IActionResult> PutNoteContent(Guid? noteid, [FromBody] string jsonContent)
    {
        var result = await _notesService.PutNoteAsync(noteid, jsonContent, NoteChangeType.Content);

        return ProcessResponce(result);
    }

    //[Authorize]
    [HttpDelete("ClearUsers/noteid={noteid}&type={type}")]
    public async Task<IActionResult> ClearNoteUsers(Guid? noteid, string type)
    {
        var result = await _notesService.ClearUserList(noteid, type);

        return ProcessResponce(result);
    }

    //[Authorize]
    [HttpDelete("ClearCategory/noteid={noteid}")]
    public async Task<IActionResult> ClearNoteCategory(Guid? noteid)
    {
        var result = await _notesService.ChangeNoteCategoryAsync(noteid, null, true);

        return ProcessResponce(result);
    }

    //[Authorize]
    [HttpPut("ChangeCategory/noteid={noteid}/newCategory={categoryid}")]
    public async Task<IActionResult> ChangeNoteCategory(Guid? noteid, Guid? categoryid)
    {
        var result = await _notesService.ChangeNoteCategoryAsync(noteid, categoryid, false);

        return ProcessResponce(result);
    }

    //[Authorize]
    [HttpDelete("SetComment/noteid={noteid}")]
    public async Task<IActionResult> ChangeNoteComment(Guid? noteid)
    {
        var result = await _notesService.ChangeNoteState(noteid, NoteState.ChangeComment);

        return ProcessResponce(result);
    }

    //[Authorize]
    [HttpPut("ChangeRole/userid={userid}&noteid={noteid}&newRole={newRole}")]
    public async Task<IActionResult> ChangeRoleNoteUser(Guid userid, Guid noteid, string newRole)
    {
        var result = await _notesService.ChangeRoleAsync(userid, noteid, newRole);

        return ProcessResponce(result);
    }

    //[Authorize]
    [HttpPost]
    public async Task<ActionResult<NoteDto>> PostNote([FromBody] NewNote newNote)
    {
        var note = await _notesService.PostNoteAsync(newNote);

        if (note is null)
            return BadRequest();

        return Created("", note);
    }

    //[Authorize]
    [HttpDelete("Archive/noteid={noteid}")]
    public async Task<IActionResult> ArchiveNote(Guid? noteid)
    {
        var result = await _notesService.ChangeNoteState(noteid, NoteState.Archive);

        return ProcessResponce(result);
    }

    //[Authorize]
    [HttpDelete("Trash/noteid={noteid}")]
    public async Task<IActionResult> TrashNote(Guid? noteid)
    {
        var result = await _notesService.ChangeNoteState(noteid, NoteState.Trash);

        return ProcessResponce(result);
    }

    //[Authorize]
    [HttpDelete("Return/noteid={noteid}")]
    public async Task<IActionResult> ReturnNote(Guid? noteid)
    {
        var result = await _notesService.ChangeNoteState(noteid, NoteState.Activate);

        return ProcessResponce(result);
    }

    //[Authorize]
    [HttpDelete("noteid={noteid}")]
    public async Task<IActionResult> DeleteNote(Guid? noteid)
    {
        var result = await _notesService.DeleteNoteAsync(noteid);

        return ProcessResponce(result);
    }

    private IActionResult ProcessResponce(bool? result)
    {
        if (result is null)
            return NotFound();

        return result.Value ? NoContent() : BadRequest();
    }
}
