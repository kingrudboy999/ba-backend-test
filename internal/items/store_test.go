package items

import (
	"errors"
	"strings"
	"sync"
	"testing"
)

func TestCreateListDelete(t *testing.T) {
	s := NewStore()
	it, err := s.Create("  Milk  ")
	if err != nil {
		t.Fatal(err)
	}
	if it.Name != "Milk" || it.ID != 1 {
		t.Fatalf("got %+v", it)
	}
	if got := s.List(); len(got) != 1 || got[0] != it {
		t.Fatalf("list = %+v", got)
	}
	if err := s.Delete(it.ID); err != nil {
		t.Fatal(err)
	}
	if err := s.Delete(it.ID); !errors.Is(err, ErrNotFound) {
		t.Fatalf("second delete = %v, want ErrNotFound", err)
	}
}

func TestInvalidNames(t *testing.T) {
	s := NewStore()
	for _, name := range []string{"", "   "} {
		if _, err := s.Create(name); !errors.Is(err, ErrNameRequired) {
			t.Errorf("Create(%q) = %v", name, err)
		}
	}
	if _, err := s.Create(strings.Repeat("é", 201)); !errors.Is(err, ErrNameTooLong) {
		t.Errorf("long name = %v", err)
	}
	if _, err := s.Create(strings.Repeat("é", 200)); err != nil {
		t.Errorf("200 characters should be allowed: %v", err)
	}
}

func TestConcurrentCreates(t *testing.T) {
	s := NewStore()
	var wg sync.WaitGroup
	for range 50 {
		wg.Add(1)
		go func() {
			defer wg.Done()
			if _, err := s.Create("x"); err != nil {
				t.Error(err)
			}
		}()
	}
	wg.Wait()
	seen := map[int]bool{}
	for _, it := range s.List() {
		if seen[it.ID] {
			t.Fatalf("duplicate id %d", it.ID)
		}
		seen[it.ID] = true
	}
	if len(seen) != 50 {
		t.Fatalf("got %d items, want 50", len(seen))
	}
}
