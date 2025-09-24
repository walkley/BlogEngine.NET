using BlogEngine.Core.Data.Models;
using BlogEngine.Tests.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Web.Http;
using System.Web.Http.Controllers;
using System.Web.Http.Hosting;
using System.Web.Http.Routing;

namespace BlogEngine.Tests.WebApi
{
    [TestClass]
    public class PackagesControllerTests
    {
        private PackagesController _ctrl;

        [TestInitialize]
        public void Init()
        {
            _ctrl = new PackagesController(new FakePackagesRepository());

            var config = new HttpConfiguration();
            var request = new HttpRequestMessage(HttpMethod.Post, "http://localhost/be/api");
            var route = config.Routes.MapHttpRoute("DefaultApi", "api/{controller}/{id}");
            var routeData = new HttpRouteData(route, new HttpRouteValueDictionary { { "controller", "packages" } });

// Set ControllerContext using reflection since the property may not be directly accessible
            var controllerContextProperty = typeof(PackagesController).GetProperty("ControllerContext");
            if (controllerContextProperty != null)
            {
                controllerContextProperty.SetValue(_ctrl, new HttpControllerContext(config, routeData, request));
            }

// Set Request using reflection
            var requestProperty = typeof(PackagesController).GetProperty("Request");
            if (requestProperty != null)
            {
                requestProperty.SetValue(_ctrl, request);
                request.Properties[HttpPropertyKeys.HttpConfigurationKey] = config;
            }
        }

        [TestMethod]
        public void PackagesControllerGet()
        {
            var results = _ctrl.Get(0, 0);
            Assert.IsTrue(results.Any());
        }

        [TestMethod]
        public void PackagesControllerGetById()
        {
            var item = _ctrl.Get("test");
            Assert.IsNotNull(item);
        }

        [TestMethod]
        public void PackageControllerUpdate()
        {
            var result = _ctrl.Update(new Package() { Id = "test" });
            Assert.IsTrue(result);
        }

        [TestMethod]
        public void PackagesControllerProcessChecked()
        {
            var config = new HttpConfiguration();
            var request = new HttpRequestMessage(HttpMethod.Post, "http://localhost/be/api");
            var route = config.Routes.MapHttpRoute("DefaultApi", "api/{controller}/{id}");
            var routeData = new HttpRouteData(route, new HttpRouteValueDictionary { { "id", "install" } });

// Set ControllerContext using reflection since the property may not be directly accessible
            var controllerContextProperty = typeof(PackagesController).GetProperty("ControllerContext");
            if (controllerContextProperty != null)
            {
                controllerContextProperty.SetValue(_ctrl, new HttpControllerContext(config, routeData, request));
            }

// Set Request using reflection
            var requestProperty = typeof(PackagesController).GetProperty("Request");
            if (requestProperty != null)
            {
                requestProperty.SetValue(_ctrl, request);
                request.Properties[HttpPropertyKeys.HttpConfigurationKey] = config;
            }

            var items = new List<Package>();
            items.Add(new Package() { Id = "test" });

            var result = _ctrl.ProcessChecked(items);
            Assert.IsTrue(result.IsSuccessStatusCode);
        }
    }
}
