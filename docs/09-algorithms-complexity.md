# Algorithms & Time Complexity

> Tech II (90 min) includes live coding. Know these patterns cold.

---

## Big-O Cheat Sheet

| Complexity | Name | Example |
|-----------|------|---------|
| O(1) | Constant | Hash map lookup, array index access |
| O(log n) | Logarithmic | Binary search |
| O(n) | Linear | Loop through array once |
| O(n log n) | Linearithmic | Merge sort, efficient sorting |
| O(n²) | Quadratic | Nested loops, bubble sort |
| O(2ⁿ) | Exponential | Recursive fibonacci (naive) |

### Space Complexity

Same notation — how much extra memory grows with input size.

---

## Pattern 1: Two Pointers

**Problem:** Find two numbers in sorted array that sum to target.

```typescript
function twoSumSorted(nums: number[], target: number): [number, number] | null {
  let left = 0;
  let right = nums.length - 1;

  while (left < right) {
    const sum = nums[left] + nums[right];
    if (sum === target) return [left, right];
    if (sum < target) left++;
    else right--;
  }
  return null;
}
// Time: O(n), Space: O(1)
// WHY: Array is sorted — moving left up increases sum, moving right down decreases it
```

**E-commerce example:** Find two products whose prices sum to a gift card balance.

---

## Pattern 2: Hash Map / Dictionary

**Problem:** Find first non-repeating character in string.

```typescript
function firstUniqueChar(s: string): number {
  const count = new Map<string, number>();

  for (const char of s) {
    count.set(char, (count.get(char) ?? 0) + 1);
  }

  for (let i = 0; i < s.length; i++) {
    if (count.get(s[i]) === 1) return i;
  }
  return -1;
}
// Time: O(n), Space: O(k) where k = unique characters
```

**Problem:** Two sum (unsorted array).

```typescript
function twoSum(nums: number[], target: number): [number, number] | null {
  const seen = new Map<number, number>();  // value → index

  for (let i = 0; i < nums.length; i++) {
    const complement = target - nums[i];
    if (seen.has(complement)) {
      return [seen.get(complement)!, i];
    }
    seen.set(nums[i], i);
  }
  return null;
}
// Time: O(n), Space: O(n)
// Interview tip: ALWAYS mention trade-off — faster time, more space
```

---

## Pattern 3: Sliding Window

**Problem:** Maximum sum of subarray of size k.

```typescript
function maxSumSubarray(nums: number[], k: number): number {
  let windowSum = 0;
  for (let i = 0; i < k; i++) windowSum += nums[i];

  let maxSum = windowSum;
  for (let i = k; i < nums.length; i++) {
    windowSum += nums[i] - nums[i - k];  // Slide: add new, remove old
    maxSum = Math.max(maxSum, windowSum);
  }
  return maxSum;
}
// Time: O(n), Space: O(1)
// Naive approach (recalculate each window): O(n × k)
```

**E-commerce example:** Highest revenue in any 7-day window from daily sales data.

---

## Pattern 4: Binary Search

**Problem:** Search in sorted array.

```typescript
function binarySearch(nums: number[], target: number): number {
  let left = 0, right = nums.length - 1;

  while (left <= right) {
    const mid = Math.floor((left + right) / 2);
    if (nums[mid] === target) return mid;
    if (nums[mid] < target) left = mid + 1;
    else right = mid - 1;
  }
  return -1;
}
// Time: O(log n), Space: O(1)
// Requires: sorted input
```

**E-commerce example:** Find product price in sorted catalog for "price range" feature.

---

## Pattern 5: BFS / DFS (Tree/Graph)

**Problem:** Category tree — find all products in a category and its subcategories.

```typescript
interface CategoryNode {
  id: number;
  name: string;
  children: CategoryNode[];
  productIds: number[];
}

function getAllProductIds(root: CategoryNode): number[] {
  const result: number[] = [];
  const queue: CategoryNode[] = [root];  // BFS

  while (queue.length > 0) {
    const node = queue.shift()!;
    result.push(...node.productIds);
    queue.push(...node.children);
  }
  return result;
}
// Time: O(n) where n = total nodes, Space: O(w) where w = max width
```

---

## Pattern 6: Stack

**Problem:** Valid parentheses.

```typescript
function isValid(s: string): boolean {
  const stack: string[] = [];
  const pairs: Record<string, string> = { ')': '(', '}': '{', ']': '[' };

  for (const char of s) {
    if ('({['.includes(char)) {
      stack.push(char);
    } else {
      if (stack.pop() !== pairs[char]) return false;
    }
  }
  return stack.length === 0;
}
// Time: O(n), Space: O(n)
```

---

## How to Approach Live Coding (Interview Process)

### Step-by-Step (Say This Out Loud!)

1. **Clarify inputs/outputs:** "Is the array sorted? Can there be duplicates? What's the expected output format?"
2. **Examples:** Work through 2-3 examples including edge cases (empty, single element)
3. **Brute force first:** "Naively, I'd loop through all pairs — O(n²). Can we do better?"
4. **Optimize:** Identify pattern (hash map, two pointers, etc.)
5. **State complexity:** "Time O(n), Space O(n) for the hash map"
6. **Code:** Write clean, readable code with meaningful variable names
7. **Test:** Walk through your code with an example
8. **Edge cases:** Empty input, single element, all same values

### What Interviewers Look For

- ✅ Communication — think out loud
- ✅ Correctness — handles edge cases
- ✅ Complexity analysis — before AND after optimization
- ✅ Clean code — not clever one-liners
- ❌ Silent coding for 10 minutes
- ❌ Jumping to optimal solution without explaining brute force

---

## E-Commerce Specific Problems to Practice

| Problem | Pattern | Complexity |
|---------|---------|------------|
| Find products matching budget | Two pointers / Knapsack | O(n log n) |
| Shopping cart item deduplication | Hash set | O(n) |
| Order history pagination | Offset/limit or cursor | O(1) per page with cursor |
| Top K best-selling products | Heap / sorting | O(n log k) |
| Search autocomplete | Trie | O(m) per query |
| Detect duplicate orders | Hash set on idempotency key | O(1) lookup |

---

## C# Version (For Backend Live Coding)

```csharp
// Two Sum — Dictionary approach
public int[] TwoSum(int[] nums, int target)
{
    var seen = new Dictionary<int, int>();
    for (int i = 0; i < nums.Length; i++)
    {
        int complement = target - nums[i];
        if (seen.TryGetValue(complement, out int index))
            return new[] { index, i };
        seen[nums[i]] = i;
    }
    return Array.Empty<int>();
}
// Time: O(n), Space: O(n)
```

---

## Quick Revision Checklist

- [ ] Can explain Big-O for: O(1), O(n), O(n²), O(log n), O(n log n)
- [ ] Can solve Two Sum in both hash map and two-pointer (sorted) variants
- [ ] Can explain sliding window with an example
- [ ] Practice saying complexity OUT LOUD before and after optimization
- [ ] Do 2-3 LeetCode Easy/Medium tonight: Two Sum, Valid Parentheses, Max Subarray
