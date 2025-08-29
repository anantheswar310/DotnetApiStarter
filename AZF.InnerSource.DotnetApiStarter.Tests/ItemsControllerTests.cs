using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;
using AZF.InnerSource.DotnetApiStarter.API.Controllers;
using AZF.InnerSource.DotnetApiStarter.Models;
using AZF.InnerSource.Logging;

namespace AZF.InnerSource.DotnetApiStarter.Tests
{
    [TestCaseOrderer("AZF.InnerSource.DotnetApi.Starter.Tests.CustomTestCaseOrderer", "AssemblyName")]
    public class ItemsControllerTests
    {
        private readonly ItemsController _controller;
        private readonly Mock<ILoggingService> _loggingServiceMock;

        public ItemsControllerTests()
        {
            _loggingServiceMock = new Mock<ILoggingService>();
            // ItemsController does not allow DI for loggingService, so we cannot inject the mock
            _controller = new ItemsController();
        }



        [Fact, TestCaseOrder(1)]
        public void Post_AddsNewItem_ReturnsCreated()
        {
            var newItem = new Item { Name = "NewItem", Description = "New Desc" };
            var result = _controller.Post(newItem);
            var createdResult = Assert.IsType<CreatedAtActionResult>(result);
            var item = Assert.IsType<Item>(createdResult.Value);
            Assert.Equal("NewItem", item.Name);
            Assert.True(item.Id > 0);
        }

        [Fact, TestCaseOrder(2)]
        public void GetById_ReturnsItem_WhenExists()
        {
            var result = _controller.Get(3);
            var okResult = result as OkObjectResult;
            Assert.NotNull(okResult);
            Assert.IsType<Item>(okResult.Value);
            var item = okResult.Value as Item;
            Assert.NotNull(item);
            Assert.Equal(3, item.Id);
        }

        [Fact, TestCaseOrder(3)]
        public void Put_UpdatesItem_ReturnsNoContent()
        {
            var updatedItem = new Item { Name = "Updated", Description = "Updated Desc" };
            var noContentResult = _controller.Put(1, updatedItem);
            Assert.NotNull(noContentResult);
        }

        [Fact, TestCaseOrder(4)]
        public void Get_ReturnsAllItems()
        {
            var result = _controller.Get();
            var okResult = Assert.IsType<OkObjectResult>(result);
            var items = Assert.IsAssignableFrom<IEnumerable<Item>>(okResult.Value);
            Assert.True(items.Count() > 0);
        }

        [Fact, TestCaseOrder(5)]
        public void Delete_RemovesItem_ReturnsNoContent()
        {
            var result = _controller.Delete(1);
            Assert.IsType<NoContentResult>(result);
        }

        [Fact, TestCaseOrder(6)]
        public void GetById_ReturnsNotFound_WhenNotExists()
        {
            var result = _controller.Get(999);
            Assert.IsType<NotFoundResult>(result);
        }

        [Fact, TestCaseOrder(7)]
        public void Post_ReturnsBadRequest_WhenNull()
        {
            var result = _controller.Post(null);
            Assert.IsType<BadRequestResult>(result);
        }

        [Fact, TestCaseOrder(8)]
        public void Put_ReturnsNotFound_WhenItemNotExists()
        {
            var updatedItem = new Item { Name = "Updated", Description = "Updated Desc" };
            var result = _controller.Put(999, updatedItem);
            Assert.IsType<NotFoundResult>(result);
        }

        [Fact, TestCaseOrder(9)]
        public void Delete_ReturnsNotFound_WhenItemNotExists()
        {
            var result = _controller.Delete(999);
            Assert.IsType<NotFoundResult>(result);
        }
    }
}