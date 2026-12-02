using Core.DTOs;
using Core.Entities;
using Riok.Mapperly.Abstractions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using System.Threading.Tasks;

namespace Core.Mappings
{
    [Mapper(RequiredMappingStrategy = RequiredMappingStrategy.None)]
    public static partial class CartItemMapper
    {
        [MapProperty("Product.Name", nameof(CartItemResponseDto.ProductName))]
        [MapProperty("Product.ImageUrls", nameof(CartItemResponseDto.ImageUrls))]
        [MapProperty("Product.Price", nameof(CartItemResponseDto.UnitPrice))]
        public static partial CartItemResponseDto ToResponseDto(CartItem item);

        public static partial List<CartItemResponseDto> ToResponseDtoList(List<CartItem> items);

        public static partial CartItem ToEntity(AddToCartDto dto);

        public static partial void UpdateEntityFromDto(CartItemUpdateDto dto, CartItem entity);

        private static decimal MapTotalPrice(CartItem item)
        {
            return item.Quantity * item.Product.Price;
        }
    }
}
