export interface CartItem {
  ticketTypeId: string
  quantity: number
  price: number
  currency: string
}

export interface Cart {
  customerId: string
  items: CartItem[]
}
