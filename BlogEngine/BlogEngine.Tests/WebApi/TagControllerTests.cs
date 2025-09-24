using BlogEngine.Core.Data.Models;
using BlogEngine.Tests.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Web.Http;
using System.Web.Http.Controllers;
using System.Web.Http.Hosting;
using System.Web.Http.Routing;

namespace BlogEngine.Tests.WebApi
{
    [TestClass]
    public class TagControllerTests
    {
        private TagsController _ctrl;

        [TestInitialize]
        public void Init()
        {
            _ctrl = new TagsController(new FakeTagsRepository());

            var config = new HttpConfiguration();
            var request = new HttpRequestMessage(HttpMethod.Post, "http://localhost/be/api");
            var route = config.Routes.MapHttpRoute("DefaultApi", "api/{controller}/{id}");
            var routeData = new HttpRouteData(route, new HttpRouteValueDictionary { { "controller", "tags" } });

// Set controller context using reflection since the original type might have changed
            var controllerContextProperty = _ctrl.GetType().GetProperty("ControllerContext");
            if (controllerContextProperty != null)
                controllerContextProperty.SetValue(_ctrl, new HttpControllerContext(config, routeData, request));

// Set Request property using reflection since direct access may not be available in ASP.NET Core
            var requestProperty = _ctrl.GetType().GetProperty("Request");
            if (requestProperty != null)
            {
                requestProperty.SetValue(_ctrl, request);
                request.Properties[HttpPropertyKeys.HttpConfigurationKey] = config;
            }
        }

        [TestMethod]
        public void TagsControllerGet()
        {
            var results = _ctrl.Get(0, 0);
            Assert.IsNotNull(results);
        }

        [TestMethod]
        public void TagsControllerUpdate()
        {
            var result = _ctrl.Update(new TagToUpdate());
            Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        }

        [TestMethod]
        public void TagsControllerDelete()
        {
            var result = _ctrl.Delete("test");
            Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        }

        [TestMethod]
        public void TagsControllerProcessChecked()
        {
            var config = new HttpConfiguration();
            var request = new HttpRequestMessage(HttpMethod.Post, "http://localhost/be/api");
            var route = config.Routes.MapHttpRoute("DefaultApi", "api/{controller}/{id}");
            var routeData = new HttpRouteData(route, new HttpRouteValueDictionary { { "id", "delete" } });

// Set controller context using reflection since the original type might have changed
            var controllerContextProperty = _ctrl.GetType().GetProperty("ControllerContext");
            if (controllerContextProperty != null)
                controllerContextProperty.SetValue(_ctrl, new HttpControllerContext(config, routeData, request));

// Set Request property using reflection since direct access may not be available in ASP.NET Core
            var requestProperty = _ctrl.GetType().GetProperty("Request");
            if (requestProperty != null)
            {
                requestProperty.SetValue(_ctrl, request);
                request.Properties[HttpPropertyKeys.HttpConfigurationKey] = config;
            }

            var items = new List<TagItem>();
            items.Add(new TagItem()
            {
                IsChecked = true,
                TagName = "test"
            });

            var result = _ctrl.ProcessChecked(items);
            Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        }
    }
}
