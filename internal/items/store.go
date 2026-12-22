// Package items is the example resource.
//
// The items are kept in memory, so they reset when the server restarts: replace Store with a database
// (for example PostgreSQL through DATABASE_URL) for real data.
package items

import (
	"errors"
	"strings"
	"sync"
	"unicode/utf8"
)

// Item is one stored item.
type Item struct {
	ID   int    `json:"id"`
	Name string `json:"name"`
}

// Errors returned by Store.
var (
	ErrNameRequired = errors.New("name is required")
	ErrNameTooLong  = errors.New("name is too long (200 characters at most)")
	ErrNotFound     = errors.New("not found")
)

// Store is a list of items that is safe to use from several requests at once.
type Store struct {
	mu     sync.Mutex
	items  []Item
	nextID int
}

// NewStore returns an empty store.
func NewStore() *Store { return &Store{nextID: 1} }

// List returns a copy of every item.
func (s *Store) List() []Item {
	s.mu.Lock()
	defer s.mu.Unlock()
	return append([]Item{}, s.items...)
}

// Create adds an item with the trimmed name.
func (s *Store) Create(name string) (Item, error) {
	name = strings.TrimSpace(name)
	if name == "" {
		return Item{}, ErrNameRequired
	}
	if utf8.RuneCountInString(name) > 200 {
		return Item{}, ErrNameTooLong
	}
	s.mu.Lock()
	defer s.mu.Unlock()
	it := Item{ID: s.nextID, Name: name}
	s.nextID++
	s.items = append(s.items, it)
	return it, nil
}

// Delete removes the item with the id.
func (s *Store) Delete(id int) error {
	s.mu.Lock()
	defer s.mu.Unlock()
	for i, it := range s.items {
		if it.ID == id {
			s.items = append(s.items[:i], s.items[i+1:]...)
			return nil
		}
	}
	return ErrNotFound
}
