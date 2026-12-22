//! The example resource.
//!
//! The items are kept in memory, so they reset when the server restarts: replace `Store` with a database
//! (for example PostgreSQL through `DATABASE_URL`) for real data.

use serde::Serialize;

#[derive(Debug, Clone, PartialEq, Eq, Serialize)]
pub struct Item {
    pub id: u64,
    pub name: String,
}

#[derive(Debug, PartialEq, Eq)]
pub enum ItemError {
    NameRequired,
    NameTooLong,
    NotFound,
}

impl ItemError {
    pub fn message(&self) -> &'static str {
        match self {
            ItemError::NameRequired => "name is required",
            ItemError::NameTooLong => "name is too long (200 characters at most)",
            ItemError::NotFound => "Not found",
        }
    }
}

#[derive(Debug)]
pub struct Store {
    items: Vec<Item>,
    next_id: u64,
}

impl Default for Store {
    fn default() -> Self {
        Store {
            items: Vec::new(),
            next_id: 1,
        }
    }
}

impl Store {
    pub fn list(&self) -> Vec<Item> {
        self.items.clone()
    }

    pub fn create(&mut self, name: &str) -> Result<Item, ItemError> {
        let name = name.trim();
        if name.is_empty() {
            return Err(ItemError::NameRequired);
        }
        if name.chars().count() > 200 {
            return Err(ItemError::NameTooLong);
        }
        let item = Item {
            id: self.next_id,
            name: name.to_string(),
        };
        self.next_id += 1;
        self.items.push(item.clone());
        Ok(item)
    }

    pub fn delete(&mut self, id: u64) -> Result<(), ItemError> {
        let index = self
            .items
            .iter()
            .position(|it| it.id == id)
            .ok_or(ItemError::NotFound)?;
        self.items.remove(index);
        Ok(())
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn create_list_delete() {
        let mut store = Store::default();
        let milk = store.create("  Milk  ").unwrap();
        assert_eq!(
            milk,
            Item {
                id: 1,
                name: "Milk".into()
            }
        );
        assert_eq!(store.list(), vec![milk.clone()]);
        store.delete(milk.id).unwrap();
        assert_eq!(store.delete(milk.id), Err(ItemError::NotFound));
    }

    #[test]
    fn invalid_names() {
        let mut store = Store::default();
        assert_eq!(store.create("   "), Err(ItemError::NameRequired));
        assert_eq!(store.create(&"é".repeat(201)), Err(ItemError::NameTooLong));
        assert!(store.create(&"é".repeat(200)).is_ok());
    }
}
