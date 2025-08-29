using Microsoft.AspNetCore.Mvc;
using AZF.InnerSource.DotnetApiStarter.Models;
using AZF.InnerSource.Logging;

namespace AZF.InnerSource.DotnetApiStarter.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ItemsController : ControllerBase
    {
        private readonly ILoggingService loggingService;
        public ItemsController()
        {
            this.loggingService = new FileSystemLogger();
        }
        private static List<Item> Items = new List<Item>
        {
            new Item { Id = 1, Name = "Item1", Description = "First Item" },
            new Item { Id = 2, Name = "Item2", Description = "Second Item" }
        };

        // GET: api/items
        [HttpGet]
        public IActionResult Get()
        {
            loggingService.LogInfo("Get Request Received");
            return Ok(Items);
        }

        // GET: api/items/1
        [HttpGet("{id}")]
        public IActionResult Get(int id)
        {
            var item = Items.FirstOrDefault(i => i.Id == id);
            if (item == null) return NotFound();
            return Ok(item);
        }

        // POST: api/items
        [HttpPost]
        public IActionResult Post([FromBody] Item? newItem)
        {
            if (newItem == null) return BadRequest();
            newItem.Id = Items.Count > 0 ? Items.Max(i => i.Id) + 1 : 1;
            Items.Add(newItem);
            return CreatedAtAction(nameof(Get), new { id = newItem.Id }, newItem);
        }

        // PUT: api/items/1
        [HttpPut("{id}")]
        public IActionResult Put(int id, [FromBody] Item updatedItem)
        {
            var item = Items.FirstOrDefault(i => i.Id == id);
            if (item == null) return NotFound();

            item.Name = updatedItem.Name;
            item.Description = updatedItem.Description;

            return NoContent();
        }

        // DELETE: api/items/1
        [HttpDelete("{id}")]
        public IActionResult Delete(int id)
        {
            var item = Items.FirstOrDefault(i => i.Id == id);
            if (item == null) return NotFound();

            Items.Remove(item);
            return NoContent();
        }
    }
}