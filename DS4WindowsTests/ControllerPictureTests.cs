using System.Windows.Controls;
using DS4Windows;
using DS4WinWPF.DS4Forms;
using DS4WinWPF.DS4Forms.ViewModels;
using Path = System.Windows.Shapes.Path;

namespace DS4WindowsTests
{
    [TestClass]
    public class ControllerPictureTests
    {
        [TestMethod]
        [DataRow("dualSenseAreas", 30)]
        [DataRow("dualShock4Areas", 29)]
        public void EveryAreaHasARowInTheMappingList(string areasName, int expectedCount)
        {
            List<DS4Controls> controls = new();
            Exception error = null;
            Thread thread = new(() =>
            {
                try
                {
                    _ = System.IO.Packaging.PackUriHelper.UriSchemePack; // registers pack://
                    Canvas areas = (Canvas)new ControllerPicture().FindName(areasName);
                    controls.AddRange(areas.Children.OfType<Path>()
                        .Where(area => area.Tag is DS4Controls).Select(area => (DS4Controls)area.Tag));
                }
                catch (Exception ex)
                {
                    error = ex;
                }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();

            Assert.IsNull(error, error?.ToString());
            Assert.AreEqual(expectedCount, controls.Distinct().Count());
            Assert.AreEqual(controls.Count, controls.Distinct().Count());

            MappingListViewModel mappingList = new(0, OutContType.X360);
            foreach (DS4Controls control in controls)
            {
                Assert.IsTrue(mappingList.ControlIndexMap.ContainsKey(control), $"{control} has no row");
            }
        }
    }
}
