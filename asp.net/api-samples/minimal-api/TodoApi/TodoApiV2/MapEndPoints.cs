using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace TodoApiV2;

public static class MapEndpoints
{
    public static RouteGroupBuilder MapTodosApi(this RouteGroupBuilder group)
    {
        group.MapGet("/", GetAllTodos);
        group.MapGet("/completed", GetCompleteTodos);
        group.MapGet("/{id}", GetTodo);
        group.MapPost("/", CreateTodo);
        group.MapPut("/{id}", UpdateTodo);
        group.MapDelete("/{id}", DeleteTodo);

        return group;
    }

    static async Task<Ok<TodoItemDTO[]>> GetAllTodos(TodoDb db)
    {
        return TypedResults.Ok(await db.Todos.Select(x => new TodoItemDTO(x)).ToArrayAsync());
    }

    static async Task<Ok<List<TodoItemDTO>>> GetCompleteTodos(TodoDb db)
    {
        return TypedResults.Ok(await db.Todos.Where(t => t.IsComplete).Select(x => new TodoItemDTO(x)).ToListAsync());
    }

    static async Task<Results<Ok<TodoItemDTO>, NotFound>> GetTodo(int id, TodoDb db)
    {
        return await db.Todos.FindAsync(id)
            is Todo todo
                ? TypedResults.Ok(new TodoItemDTO(todo))
                : TypedResults.NotFound();
    }

    static async Task<Created<TodoItemDTO>> CreateTodo(TodoItemInputDTO input, TodoDb db, HttpRequest request)
    {
        var todoItem = new Todo
        {
            Name = input.Name,
            IsComplete = input.IsComplete,
            Secret = "Secret data"
        };
        db.Todos.Add(todoItem);
        await db.SaveChangesAsync();
        //l'Id viene stabilito dal database
        var response = new TodoItemDTO(todoItem);

        var collectionPath = request.Path.ToUriComponent().TrimEnd('/');
        return TypedResults.Created($"{request.PathBase}{collectionPath}/{response.Id}", response);
    }

    static async Task<Results<NotFound, NoContent>> UpdateTodo(int id, TodoItemInputDTO input, TodoDb db)
    {
        var todo = await db.Todos.FindAsync(id);

        if (todo is null) return TypedResults.NotFound();

        todo.Name = input.Name;
        todo.IsComplete = input.IsComplete;

        await db.SaveChangesAsync();

        return TypedResults.NoContent();
    }
    static async Task<Results<NoContent, NotFound>> DeleteTodo(int id, TodoDb db)
    {
        if (await db.Todos.FindAsync(id) is Todo todo)
        {
            db.Todos.Remove(todo);
            await db.SaveChangesAsync();
            return TypedResults.NoContent();
        }
        return TypedResults.NotFound();
    }

}

