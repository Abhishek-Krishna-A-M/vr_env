using System.IO;
using System.Collections.Generic;
using System.Text;
using System.Xml;

namespace Unity.XR.Management.AndroidManifest.Editor
{
    /// <summary>
    /// This class holds information that should be displayed in an Editor tooltip for a given package.
    /// </summary>
    class AndroidManifestDocument : XmlDocument
    {
        internal const string k_AndroidXmlNamespace = "http://schemas.android.com/apk/res/android";

        readonly string m_Path;

        internal AndroidManifestDocument()
        {
            var namespaceManager = new XmlNamespaceManager(NameTable);
            namespaceManager.AddNamespace("android", k_AndroidXmlNamespace);
        }

        internal AndroidManifestDocument(string path)
        {
            m_Path = path;

            using (var reader = new XmlTextReader(m_Path))
            {
                reader.Read();
                Load(reader);
            }

            var namespaceManager = new XmlNamespaceManager(NameTable);
            namespaceManager.AddNamespace("android", k_AndroidXmlNamespace);
        }

        internal string Save()
        {
            return SaveAs(m_Path);
        }

        internal string SaveAs(string path)
        {
            // ensure the folder exists so that the XmlTextWriter doesn't fail
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using var writer = new XmlTextWriter(path, new UTF8Encoding(false));
            writer.Formatting = Formatting.Indented;
            Save(writer);

            return path;
        }

        internal void CreateNewElement(List<string> path, Dictionary<string, string> attributes)
        {
            // Look up for closest parent node to new leaf node
            XmlElement parentNode, node = null;
            int nextNodeIndex = -1;
            do
            {
                nextNodeIndex++;
                parentNode = node;
                node = (XmlElement)(parentNode == null ?
                     SelectSingleNode(path[nextNodeIndex]) :
                    parentNode.SelectSingleNode(path[nextNodeIndex]));
            } while (node != null && nextNodeIndex < path.Count - 1);

            // If nodes are missing between root and leaf, fill out hierarchy including leaf node
            for (int i = nextNodeIndex; i < path.Count; i++)
            {
                node = CreateElement(path[i]);
                parentNode.AppendChild(node);
                parentNode = node;
            }

            // Apply attributes to leaf node
            foreach (var attributePair in attributes)
            {
                node.SetAttribute(attributePair.Key, k_AndroidXmlNamespace, attributePair.Value);
            }
        }

        internal struct PathNode
        {
            public XmlElement parent;
            public XmlElement node;
            public int DepthIndex;
        };

        internal void CreateNewElementInAllPaths(List<string> path, Dictionary<string, string> attributes)
        {
            // Nodes that match the path, just need to add attributes
            var nodesToEdit = new List<XmlElement>();
            // Nodes that are missing the full path, hence, the desired node and its parents should be created
            var incompletePathNodes = new List<PathNode>();

            var nodesToCheckQueue = new Queue<PathNode>();
            if (DocumentElement.Name.Equals(path[0]))
            {
                nodesToCheckQueue.Enqueue(new PathNode { parent = null, node = DocumentElement, DepthIndex = 0 });
            }
            else
            {
                incompletePathNodes.Add(new PathNode { parent = null, node = DocumentElement, DepthIndex = 0 });
            }

            var targetNodeName = path[^1];

            while (nodesToCheckQueue.Count > 0)
            {
                var currentNode = nodesToCheckQueue.Dequeue();

                var nextPathIndex = currentNode.DepthIndex + 1;

                if (currentNode.node.ChildNodes.Count == 0 || nextPathIndex >= path.Count)
                {
                    // No children left, needs to add elements to complete the path
                    var incompletePathNode = targetNodeName.Equals(currentNode.node.Name) ?
                        // There's a node with the same name, but attributes don't match
                        new PathNode { node = currentNode.parent, DepthIndex = currentNode.DepthIndex - 1 } :
                        // No node with the same name, create nodes in the path
                        currentNode;
                    incompletePathNodes.Add(incompletePathNode);
                    continue;
                }

                // Select only children that match the next path element
                var matchingPathChildNodes = currentNode.node.SelectNodes(path[nextPathIndex]);

                // Find if a matching child node with the attributes exists
                bool foundMatchingNode = false;
                foreach (XmlElement childNode in matchingPathChildNodes)
                {
                    if(targetNodeName.Equals(childNode.Name) && CheckNodeAttributesMatch(childNode, attributes))
                    {
                        foundMatchingNode = true;
                        break;
                    }
                }

                // If no matching node was found, add all children to the queue to continue searching
                if (!foundMatchingNode)
                {
                    foreach (XmlElement childNode in matchingPathChildNodes)
                    {
                        nodesToCheckQueue.Enqueue(new PathNode { parent = currentNode.node, node = childNode, DepthIndex = nextPathIndex });
                    }
                }
            }

            foreach (var incompletePathNode in incompletePathNodes)
            {
                var parentNode = incompletePathNode.node;
                XmlElement newNode = null;
                // If nodes are missing between root and leaf, fill out hierarchy including leaf node
                for (var i = incompletePathNode.DepthIndex + 1; i < path.Count; i++)
                {
                    newNode = CreateElement(path[i]);
                    parentNode.AppendChild(newNode);
                    parentNode = newNode;
                }
                if (newNode != null)
                {
                    // Only add new nodes that were created
                    nodesToEdit.Add(parentNode);
                }
            }

            foreach (var node in nodesToEdit)
            {
                // Apply attributes to leaf node
                foreach (var attributePair in attributes)
                {
                    node.SetAttribute(attributePair.Key, k_AndroidXmlNamespace, attributePair.Value);
                }
            }
        }

        internal void CreateNewElementIfDoesntExist(List<string> path, Dictionary<string, string> attributes)
        {
            if (!ElementExists(path, attributes))
            {
                CreateNewElement(path, attributes);
            }
        }

        internal void CreateOrOverrideElement(List<string> path, Dictionary<string, string> attributes)
        {
            // Look up for leaf node or closest
            XmlElement parentNode, node = null;
            int nextNodeIndex = -1;
            do
            {
                nextNodeIndex++;
                parentNode = node;
                node = (XmlElement)(parentNode == null ?
                     SelectSingleNode(path[nextNodeIndex]) :
                    parentNode.SelectSingleNode(path[nextNodeIndex]));
            } while (node != null && nextNodeIndex < path.Count - 1);

            // If nodes are missing between root and leaf, fill out hierarchy including leaf node
            if (node == null)
            {
                for (int i = nextNodeIndex; i < path.Count; i++)
                {
                    node = CreateElement(path[i]);
                    parentNode.AppendChild(node);
                    parentNode = node;
                }
            }

            // Apply attributes to leaf node
            foreach (var attributePair in attributes)
            {
                node.SetAttribute(attributePair.Key, k_AndroidXmlNamespace, attributePair.Value);
            }
        }

        internal void RemoveMatchingElement(List<string> elementPath, Dictionary<string, string> attributes)
        {
            var xmlNodeList = SelectNodes(string.Join("/", elementPath));

            foreach (XmlElement node in xmlNodeList)
            {
                if (CheckNodeAttributesMatch(node, attributes))
                {
                    node.ParentNode?.RemoveChild(node);
                }
            }
        }

        bool CheckNodeAttributesMatch(XmlNode node, Dictionary<string, string> attributes)
        {
            var nodeAttributes = node.Attributes;
            foreach (XmlAttribute attribute in nodeAttributes)
            {
                var name = attribute.Name;
                var lastColon = name.LastIndexOf(':');
                var rawAttributeName = lastColon >= 0 ? name.Substring(lastColon + 1) : name;
                if (!attributes.TryGetValue(rawAttributeName, out var expectedValue) || expectedValue != attribute.Value)
                {
                    return false;
                }
            }
            return true;
        }

        internal void CreateElements(IEnumerable<ManifestElement> newElements, bool allowDuplicates = true)
        {
            if(allowDuplicates)
            {
                foreach (var requirement in newElements)
                {
                    CreateNewElement(
                        requirement.ElementPath, requirement.Attributes);
                }
            }
            else
            {
                foreach (var requirement in newElements)
                {
                    CreateNewElementIfDoesntExist(
                        requirement.ElementPath, requirement.Attributes);
                }
            }
        }

        internal void OverrideElements(IEnumerable<ManifestElement> overrideElements)
        {
            // Overrides that name the element they target are applied first. An override without such a name applies
            // to every node at its path, so it has to run once the named nodes exist to reach them instead of
            // creating an extra unnamed node beside them. Requirement providers are discovered through TypeCache,
            // which gives no order, so the result must not depend on the order the overrides arrive in.
            var unnamedRequirements = new List<ManifestElement>();
            foreach (var requirement in overrideElements)
            {
                var requirementName = ManifestElementKeys.GetIdentifyingName(requirement);
                if (requirementName == null)
                {
                    unnamedRequirements.Add(requirement);
                }
                else
                {
                    OverrideNamedElement(requirement, requirementName);
                }
            }

            foreach (var requirement in unnamedRequirements)
            {
                OverrideElementAtPath(requirement);
            }
        }

        // Scopes the override to the node(s) carrying the given name so that distinct elements sharing the same path
        // aren't collapsed into one.
        void OverrideNamedElement(ManifestElement requirement, string requirementName)
        {
            var matchingNodes = SelectNodes(string.Join("/", requirement.ElementPath));

            var nodesWithMatchingName = new List<XmlElement>();
            foreach (XmlElement node in matchingNodes)
            {
                if (NodeNameMatches(node, requirementName))
                {
                    nodesWithMatchingName.Add(node);
                }
            }

            if (nodesWithMatchingName.Count == 0)
            {
                // No element with this name exists yet, so add it as a new sibling element.
                CreateNewElement(requirement.ElementPath, requirement.Attributes);
                return;
            }

            foreach (var node in nodesWithMatchingName)
            {
                OverrideNodeAttributes(node, requirement.Attributes);
            }
        }

        // Applies the override to every node at its path, including singleton elements such as <application>, and
        // creates the element when the path resolves to nothing.
        void OverrideElementAtPath(ManifestElement requirement)
        {
            var matchingNodes = SelectNodes(string.Join("/", requirement.ElementPath));

            if (matchingNodes.Count == 0)
            {
                CreateOrOverrideElement(
                    requirement.ElementPath, requirement.Attributes);
                return;
            }

            foreach (XmlElement node in matchingNodes)
            {
                OverrideNodeAttributes(node, requirement.Attributes);
            }
        }

        void OverrideNodeAttributes(XmlElement node, Dictionary<string, string> attributes)
        {
            foreach (var attributePair in attributes)
            {
                node.SetAttribute(attributePair.Key, k_AndroidXmlNamespace, attributePair.Value);
            }
        }

        bool NodeNameMatches(XmlElement node, string name)
        {
            return string.Equals(
                node.GetAttribute(ManifestElementKeys.k_NameAttribute, k_AndroidXmlNamespace), name);
        }

        internal void RemoveElements(IEnumerable<ManifestElement> removableElements)
        {
            foreach (var requirement in removableElements)
            {
                RemoveMatchingElement(
                    requirement.ElementPath, requirement.Attributes);
            }
        }

        bool ElementExists(List<string> path, Dictionary<string, string> attributes)
        {
            var existingNodeElements = SelectNodes(string.Join("/", path));
            foreach (XmlElement element in existingNodeElements)
            {
                if (CheckNodeAttributesMatch(element, attributes))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
