namespace AnimalClassifier.Tests.Recognitions
{
    using AnimalClassifier.Core.Recognitions.Classification;

    public class KnownAnimalsTests
    {
        [Fact]
        public void TheAnimals_AreInAlphabeticalOrder_EachOnce()
        {
            var knownAnimals = new KnownAnimals(["Wolf", "Cat", "Dog", "cat"]);

            Assert.Equal(["Cat", "Dog", "Wolf"], knownAnimals.Names);
            Assert.Equal(3, knownAnimals.Count);
        }

        [Theory]
        [InlineData("Cat")]
        [InlineData("cat")]
        [InlineData("CAT")]
        public void AnAnimal_IsFoundInAnyCase_AsTheModelWritesIt(string name)
        {
            Assert.Equal("Cat", new KnownAnimals(["Cat", "Dog"]).Find(name));
        }

        [Theory]
        [InlineData("Fox")]
        [InlineData("")]
        [InlineData(null)]
        public void AnAnimalTheModelDoesNotKnow_IsNotFound(string? name)
        {
            Assert.Null(new KnownAnimals(["Cat", "Dog"]).Find(name));
        }
    }
}
