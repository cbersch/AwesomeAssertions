using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.ExceptionServices;
using AwesomeAssertions.Execution;
using AwesomeAssertions.Formatting;

namespace AwesomeAssertions;

/// <summary>
/// Provides a <see cref="Which"/> property that can be used in chained assertions where the prior assertions returns a
/// single object that the assertion continues on.
/// </summary>
public class AndWhichConstraint<TParent, TSubject> : AndConstraint<TParent>
{
    private readonly AssertionChain assertionChain;
    private readonly string pathPostfix;
    private readonly object subjectLock = new();
    private TSubject subject;
    private Func<TSubject> getSubject;
    private ExceptionDispatchInfo subjectException;
    private bool subjectResolved;

    /// <summary>
    /// Creates an object that allows continuing an assertion executed through <paramref name="parent"/> and
    /// which resulted in a single <paramref name="subject"/>.
    /// </summary>
    public AndWhichConstraint(TParent parent, TSubject subject)
        : base(parent)
    {
        this.subject = subject;
        subjectResolved = true;
    }

    /// <summary>
    /// Creates an object that allows continuing an assertion executed through <paramref name="parent"/> and
    /// which resulted in a single <paramref name="subject"/> on an existing <paramref name="assertionChain"/>, but where
    /// the previous caller identifier is post-fixed with <paramref name="pathPostfix"/>.
    /// </summary>
    public AndWhichConstraint(TParent parent, TSubject subject, AssertionChain assertionChain, string pathPostfix = "")
        : base(parent)
    {
        this.subject = subject;
        subjectResolved = true;

        this.assertionChain = assertionChain;
        this.pathPostfix = pathPostfix;
    }

    /// <summary>
    /// Creates an object that allows continuing an assertion executed through <paramref name="parent"/> and
    /// which resulted in a potential collection of objects through <paramref name="subjects"/>.
    /// </summary>
    /// <remarks>
    /// If <paramref name="subjects"/> contains more than one object, a clear exception is thrown.
    /// </remarks>
    public AndWhichConstraint(TParent parent, IEnumerable<TSubject> subjects)
        : base(parent)
    {
        getSubject = () => Single(subjects);
    }

    /// <summary>
    /// Creates an object that allows continuing an assertion executed through <paramref name="parent"/> and
    /// which resulted in a potential collection of objects through <paramref name="subjects"/> on an
    /// existing <paramref name="assertionChain"/>, but where
    /// the previous caller identifier is post-fixed with <paramref name="pathPostfix"/>.
    /// </summary>
    /// <remarks>
    /// If <paramref name="subjects"/> contains more than one object, a clear exception is thrown.
    /// </remarks>
    public AndWhichConstraint(TParent parent, IEnumerable<TSubject> subjects, AssertionChain assertionChain, string pathPostfix)
        : base(parent)
    {
        getSubject = () => Single(subjects);

        this.assertionChain = assertionChain;
        this.pathPostfix = pathPostfix;
    }

    private static TSubject Single(IEnumerable<TSubject> subjects)
    {
        TSubject[] matchedElements = subjects.ToArray();

        if (matchedElements.Length > 1)
        {
            string foundObjects = string.Join(Environment.NewLine,
                matchedElements.Select(ele => "\t" + Formatter.ToString(ele)));

            string message = "More than one object found.  AwesomeAssertions cannot determine which object is meant."
                + $"  Found objects:{Environment.NewLine}{foundObjects}";

            AssertionEngine.TestFramework.Throw(message);
        }

        return matchedElements.Single();
    }

    /// <summary>
    /// Returns the single result of a prior assertion that is used to select a nested or collection item.
    /// </summary>
    /// <remarks>
    /// Just a convenience property that returns the same value as <see cref="Which"/>.
    /// </remarks>
    public TSubject Subject => Which;

    /// <summary>
    /// Returns the single result of a prior assertion that is used to select a nested or collection item.
    /// </summary>
    public TSubject Which
    {
        get
        {
            if (pathPostfix is not null and not "")
            {
                assertionChain.WithCallerPostfix(pathPostfix).ReuseOnce();
            }

            return ResolveSubject();
        }
    }

    private TSubject ResolveSubject()
    {
        if (subjectResolved)
        {
            return subject;
        }

        if (subjectException is not null)
        {
            subjectException.Throw();
        }

        lock (subjectLock)
        {
            if (subjectException is not null)
            {
                subjectException.Throw();
            }

            if (!subjectResolved)
            {
                try
                {
                    subject = getSubject();
                    getSubject = null;
                    subjectResolved = true;
                }
                catch (Exception exception)
                {
                    subjectException = ExceptionDispatchInfo.Capture(exception);
                    throw;
                }
            }

            return subject;
        }
    }
}
