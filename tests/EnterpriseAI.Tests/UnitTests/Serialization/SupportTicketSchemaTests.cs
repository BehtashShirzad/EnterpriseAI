using EnterpriseAI.Application.AI.Models.SupportTickets;
using EnterpriseAI.Infrastructure.AI.Serialization;
using System;
using System.Collections.Generic;
using System.Text;

namespace EnterpriseAI.Tests.UnitTests.Serialization
{

    public sealed class SupportTicketSchemaTests
    {
        [Fact]
        public void Create_ShouldGenerateObjectSchema()
        {
            // Act

            var schema = SupportTicketSchema.Create();

            // Assert

            Assert.Equal(
                "object",
                schema["type"]!.GetValue<string>());

            Assert.NotNull(schema["properties"]);
        }

        [Fact]
        public void Create_ShouldContainAllRequiredProperties()
        {
            // Arrange

            string[] expected =
            [
                "category",
                "issue",
                "summary",
                "product",
                "amount",
                "currency"
            ];

            // Act

            var schema = SupportTicketSchema.Create();

            // Assert

            var required = schema["required"]!
                .AsArray()
                .Select(x => x!.GetValue<string>())
                .ToArray();

            Assert.Equal(
                expected.OrderBy(x => x),
                required.OrderBy(x => x));
        }


        [Fact]
        public void Create_ShouldDisallowAdditionalProperties()
        {
            // Act

            var schema = SupportTicketSchema.Create();

            // Assert

            Assert.NotNull(schema["additionalProperties"]);

            Assert.False(
                schema["additionalProperties"]!
                    .GetValue<bool>());
        }

        [Fact]
        public void Create_ShouldContainCategoryEnumValues()
        {
            // Arrange

            var expected =
                Enum.GetNames<SupportTicketCategory>();

            // Act

            var schema = SupportTicketSchema.Create();

            // Assert

            var category =
                schema["properties"]!["category"];

            Assert.NotNull(category);

            var actual = category["enum"]!
                .AsArray()
                .Select(x => x!.GetValue<string>())
                .ToArray();

            Assert.Equal(
                expected.OrderBy(x => x),
                actual.OrderBy(x => x));
        }


        [Theory]
        [InlineData("product", "string")]
        [InlineData("amount", "number")]
        [InlineData("currency", "string")]
        public void Create_ShouldAllowNullableProperties(
    string propertyName,
    string expectedType)
        {
            // Act

            var schema = SupportTicketSchema.Create();

            // Assert

            var property =
                schema["properties"]![propertyName];

            Assert.NotNull(property);

            var types = property["type"]!
                .AsArray()
                .Select(x => x!.GetValue<string>())
                .ToArray();

            Assert.Contains(expectedType, types);
            Assert.Contains("null", types);
        }
    }


}
