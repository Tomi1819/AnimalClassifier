namespace AnimalClassifier.Controllers
{
    using AnimalClassifier.Core.Recognitions.Notes;
    using AnimalClassifier.Core.Recognitions.Notes.Models;
    using AnimalClassifier.Extensions;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;

    /// <summary>
    /// What the signed-in user wrote down about one of their recognitions,
    /// image or video, for themselves. Every answer that shows them the
    /// recognition shows its note too.
    /// </summary>
    [Route("api/recognitions/{recognitionId:int}/note")]
    [ApiController]
    [Authorize]
    public class NotesController : ControllerBase
    {
        private readonly INoteService noteService;

        public NotesController(INoteService noteService)
        {
            this.noteService = noteService;
        }

        /// <summary>
        /// Keeps a note on the recognition, in place of any it had before, and
        /// answers with the note as it is kept.
        /// </summary>
        [HttpPut]
        public async Task<ActionResult<NoteResponse>> SetNote(int recognitionId, [FromBody] NoteRequest request) =>
            Ok(await noteService.SetNoteAsync(User.RequiredId(), recognitionId, request));

        [HttpDelete]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> RemoveNote(int recognitionId)
        {
            await noteService.RemoveNoteAsync(User.RequiredId(), recognitionId);

            return NoContent();
        }
    }
}
